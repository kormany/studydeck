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
        return StartPracticeCore(deckId, mode);
    }

    public PracticeOperationResult StartAllDuePractice()
    {
        return StartPracticeCore(null, PracticeMode.DueCards);
    }

    private PracticeOperationResult StartPracticeCore(
        Guid? deckId,
        PracticeMode mode)
    {
        if (HasActivePractice)
            return PracticeOperationResult.SessionAlreadyActive;

        if (!Enum.IsDefined(mode))
            return PracticeOperationResult.InvalidMode;

        if (deckId is null && mode != PracticeMode.DueCards)
            return PracticeOperationResult.InvalidMode;

        IEnumerable<Flashcard> cards;
        string deckName;

        if (deckId is Guid id)
        {
            Deck? deck = FindDeck(id);

            if (deck is null)
                return PracticeOperationResult.DeckNotFound;

            if (deck.IsArchived)
                return PracticeOperationResult.DeckArchived;

            cards = deck.Cards;
            deckName = deck.Name;
        }
        else
        {
            cards = _decks
                .Where(deck => !deck.IsArchived)
                .SelectMany(deck => deck.Cards);

            deckName = "Daily review";
        }

        DateTime now = DateTime.UtcNow;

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
            DeckId = deckId,
            DeckName = deckName,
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
        return GetCurrentPracticeEntry().Card;
    }

    public string? GetCurrentPracticeDeckName()
    {
        return GetCurrentPracticeEntry().Deck?.Name;
    }

    private (Deck? Deck, Flashcard? Card) GetCurrentPracticeEntry()
    {
        PracticeSession? session = _activePracticeSession;

        if (session is null ||
            session.Reviews.Count >= session.CardIds.Count)
        {
            return (null, null);
        }

        Guid cardId = session.CardIds[session.Reviews.Count];

        foreach (Deck deck in _decks)
        {
            if (deck.IsArchived)
                continue;

            if (session.DeckId.HasValue &&
                deck.Id != session.DeckId.Value)
            {
                continue;
            }

            Flashcard? card = deck.Cards.FirstOrDefault(
                card => card.Id == cardId);

            if (card is not null)
                return (deck, card);
        }

        return (null, null);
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

        (Deck? deck, Flashcard? card) = GetCurrentPracticeEntry();

        if (card is null)
            return PracticeOperationResult.CardNotFound;

        if (card.Id != cardId)
            return PracticeOperationResult.InvalidCard;

        if (!session.IsAnswerRevealed)
            return PracticeOperationResult.AnswerNotRevealed;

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

        if (session.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(session.DeckName) ||
            !Enum.IsDefined(session.Mode) ||
            session.EndedAt.HasValue ||
            session.CardIds is null ||
            session.Reviews is null ||
            session.CardIds.Count == 0 ||
            session.Reviews.Count >= session.CardIds.Count ||
            (session.DeckId is null &&
             session.Mode != PracticeMode.DueCards))
        {
            throw new InvalidDataException(
                "The stored practice session is invalid.");
        }

        HashSet<Guid> validCardIds = data.Decks
            .Where(deck => !deck.IsArchived &&
                (!session.DeckId.HasValue ||
                 deck.Id == session.DeckId.Value))
            .SelectMany(deck => deck.Cards)
            .Select(card => card.Id)
            .ToHashSet();

        HashSet<Guid> sessionCardIds = new();

        foreach (Guid cardId in session.CardIds)
        {
            if (!validCardIds.Contains(cardId) ||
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
        PracticeSession? session = _activePracticeSession;

        if (session is null)
            return false;

        if (session.DeckId.HasValue)
            return session.DeckId.Value == deckId;

        Deck? deck = FindDeck(deckId);

        return deck is not null &&
            deck.Cards.Any(card => session.CardIds.Contains(card.Id));
    }

    public bool IsCardInActivePractice(Guid deckId, Guid cardId)
    {
        PracticeSession? session = _activePracticeSession;

        return session is not null &&
            (!session.DeckId.HasValue ||
             session.DeckId.Value == deckId) &&
            session.CardIds.Contains(cardId) &&
            FindCard(deckId, cardId) is not null;
    }
}