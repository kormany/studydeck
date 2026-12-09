using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model;

public partial class StudyDeckModel
{
    private PracticeSession? _activePracticeSession;

    public PracticeSession? ActivePracticeSession =>
        _activePracticeSession;

    public bool HasActivePractice =>
        _activePracticeSession is not null;

    public event EventHandler? PracticeChanged;

    private void OnPracticeChanged()
    {
        PracticeChanged?.Invoke(this, EventArgs.Empty);
    }

    public int GetDueCardCount(Guid deckId)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return 0;

        DateTime now = DateTime.UtcNow;

        return deck.Cards.Count(
            card => card.NextReviewAt <= now);
    }

    public PracticeOperationResult StartPractice(
    Guid deckId,
    PracticeMode mode)
    {
        if (HasActivePractice)
            return PracticeOperationResult.SessionAlreadyActive;

        if (!Enum.IsDefined(mode))
            return PracticeOperationResult.InvalidMode;

        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return PracticeOperationResult.DeckNotFound;

        if (deck.IsArchived)
            return PracticeOperationResult.DeckArchived;

        DateTime now = DateTime.UtcNow;

        IEnumerable<Flashcard> cards = deck.Cards;

        if (mode == PracticeMode.DueCards)
        {
            cards = cards.Where(
                card => card.NextReviewAt <= now);
        }

        List<Guid> cardIds = cards
            .OrderBy(card => card.NextReviewAt)
            .ThenBy(card => card.CreatedAt)
            .Select(card => card.Id)
            .ToList();

        if (cardIds.Count == 0)
            return PracticeOperationResult.NoCardsAvailable;

        _activePracticeSession = new PracticeSession
        {
            DeckId = deck.Id,
            DeckName = deck.Name,
            Mode = mode,
            StartedAt = now,
            CardIds = cardIds
        };

        if (!TryCommitChange(
            () => _activePracticeSession = null,
            decksChanged: false,
            practiceChanged: true))
        {
            return PracticeOperationResult.PersistenceFailed;
        }

        return PracticeOperationResult.Success;
    }

    public Flashcard? GetCurrentPracticeCard()
    {
        PracticeSession? session = _activePracticeSession;

        if (session is null)
            return null;

        int currentIndex = session.Reviews.Count;

        if (currentIndex >= session.CardIds.Count)
            return null;

        Guid cardId = session.CardIds[currentIndex];

        return FindCard(session.DeckId, cardId);
    }

    public TimeSpan? GetNextReviewInterval(ReviewRating rating)
    {
        if (_activePracticeSession?.Mode != PracticeMode.DueCards)
            return null;

        Flashcard? card = GetCurrentPracticeCard();

        if (card is null)
            return null;

        return SpacedRepetitionScheduler.CalculateNextInterval(
            card.ReviewInterval,
            rating);
    }

    public PracticeOperationResult RevealAnswer()
    {
        PracticeSession? session = _activePracticeSession;

        if (session is null)
            return PracticeOperationResult.NoActiveSession;

        if (GetCurrentPracticeCard() is null)
            return PracticeOperationResult.CardNotFound;

        if (session.IsAnswerRevealed)
            return PracticeOperationResult.Success;

        session.IsAnswerRevealed = true;

        if (!TryCommitChange(
            () => session.IsAnswerRevealed = false,
            decksChanged: false,
            practiceChanged: true))
        {
            return PracticeOperationResult.PersistenceFailed;
        }

        return PracticeOperationResult.Success;
    }

    public PracticeOperationResult RateCurrentCard(
    Guid cardId,
    ReviewRating rating,
    out PracticeSession? endedSession)
    {
        endedSession = null;

        PracticeSession? session = _activePracticeSession;

        if (session is null)
            return PracticeOperationResult.NoActiveSession;

        if (!Enum.IsDefined(rating))
            return PracticeOperationResult.InvalidRating;

        Flashcard? card = GetCurrentPracticeCard();

        if (card is null)
            return PracticeOperationResult.CardNotFound;

        if (card.Id != cardId)
            return PracticeOperationResult.InvalidCard;

        if (!session.IsAnswerRevealed)
            return PracticeOperationResult.AnswerNotRevealed;

        Deck? deck = FindDeck(session.DeckId);

        if (deck is null)
            return PracticeOperationResult.DeckNotFound;

        DateTime now = DateTime.UtcNow;

        TimeSpan previousInterval = card.ReviewInterval;
        DateTime previousNextReviewAt = card.NextReviewAt;
        DateTime? previousLastPracticedAt = deck.LastPracticedAt;

        CardReview review = new()
        {
            CardId = card.Id,
            Rating = rating,
            ReviewedAt = now
        };

        if (session.Mode == PracticeMode.DueCards)
        {
            TimeSpan nextInterval =
                SpacedRepetitionScheduler.CalculateNextInterval(
                    card.ReviewInterval,
                    rating);

            card.ReviewInterval = nextInterval;
            card.NextReviewAt = now.Add(nextInterval);
        }

        deck.LastPracticedAt = now;

        session.Reviews.Add(review);
        session.IsAnswerRevealed = false;

        bool isCompleted =
            session.Reviews.Count == session.CardIds.Count;

        if (isCompleted)
        {
            session.EndedAt = now;
            _activePracticeSession = null;
        }

        if (!TryCommitChange(() =>
        {
            card.ReviewInterval = previousInterval;
            card.NextReviewAt = previousNextReviewAt;
            deck.LastPracticedAt = previousLastPracticedAt;

            session.Reviews.Remove(review);
            session.IsAnswerRevealed = true;
            session.EndedAt = null;

            _activePracticeSession = session;
        },
        decksChanged: true,
        practiceChanged: true))
        {
            return PracticeOperationResult.PersistenceFailed;
        }

        if (isCompleted)
            endedSession = session;

        return PracticeOperationResult.Success;
    }

    public PracticeOperationResult EndPractice(
    out PracticeSession? endedSession)
    {
        endedSession = null;

        PracticeSession? session = _activePracticeSession;

        if (session is null)
            return PracticeOperationResult.NoActiveSession;

        session.EndedAt = DateTime.UtcNow;
        _activePracticeSession = null;

        if (!TryCommitChange(() =>
        {
            session.EndedAt = null;
            _activePracticeSession = session;
        },
        decksChanged: false,
        practiceChanged: true))
        {
            return PracticeOperationResult.PersistenceFailed;
        }

        endedSession = session;

        return PracticeOperationResult.Success;
    }

    private void ValidateLoadedPracticeSession(StudyDeckData data)
    {
        PracticeSession? session = data.ActivePracticeSession;

        if (session is null)
            return;

        Deck? deck = data.Decks.FirstOrDefault(
            deck => deck.Id == session.DeckId);

        if (session.Id == Guid.Empty ||
            deck is null ||
            deck.IsArchived ||
            string.IsNullOrWhiteSpace(session.DeckName) ||
            !Enum.IsDefined(session.Mode) ||
            session.EndedAt.HasValue ||
            session.CardIds is null ||
            session.Reviews is null ||
            session.CardIds.Count == 0 ||
            session.Reviews.Count >= session.CardIds.Count)
        {
            throw new InvalidDataException(
                "The stored practice session is invalid.");
        }

        HashSet<Guid> deckCardIds = deck.Cards
            .Select(card => card.Id)
            .ToHashSet();

        HashSet<Guid> sessionCardIds = new();

        foreach (Guid cardId in session.CardIds)
        {
            if (!deckCardIds.Contains(cardId) ||
                !sessionCardIds.Add(cardId))
            {
                throw new InvalidDataException(
                    "The stored practice session contains invalid cards.");
            }
        }

        for (int i = 0; i < session.Reviews.Count; i++)
        {
            CardReview review = session.Reviews[i];

            if (review is null ||
                review.CardId != session.CardIds[i] ||
                !Enum.IsDefined(review.Rating))
            {
                throw new InvalidDataException(
                    "The stored practice reviews are invalid.");
            }
        }
    }

    public bool IsDeckInActivePractice(Guid deckId)
    {
        return _activePracticeSession?.DeckId == deckId;
    }

    public bool IsCardInActivePractice(Guid deckId, Guid cardId)
    {
        PracticeSession? session = _activePracticeSession;

        return session is not null &&
            session.DeckId == deckId &&
            session.CardIds.Contains(cardId);
    }
}