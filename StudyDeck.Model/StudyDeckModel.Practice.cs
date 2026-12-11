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

    public int GetDueCardCount(Guid deckId)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return 0;

        DateTime now = DateTime.UtcNow;

        return deck.Cards.Count(card => card.NextReviewAt <= now);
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

    public (Deck? Deck, Flashcard? Card) GetCurrentPracticeEntry()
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
            if (deck.IsArchived ||
                (session.DeckId.HasValue && deck.Id != session.DeckId))
            {
                continue;
            }

            Flashcard? card = deck.Cards
                .FirstOrDefault(card => card.Id == cardId);

            if (card is not null)
                return (deck, card);
        }

        return (null, null);
    }

    public PracticeOperationResult RevealAnswer()
    {
        PracticeSession? session = _activePracticeSession;

        if (session is null)
            return PracticeOperationResult.NoActiveSession;

        if (GetCurrentPracticeEntry().Card is null)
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

        if (card is null || deck is null)
            return PracticeOperationResult.CardNotFound;

        if (card.Id != cardId)
            return PracticeOperationResult.InvalidCard;

        if (!session.IsAnswerRevealed)
            return PracticeOperationResult.AnswerNotRevealed;

        DateTime now = DateTime.UtcNow;

        TimeSpan previousInterval = card.ReviewInterval;
        DateTime previousNextReviewAt = card.NextReviewAt;
        DateTime? previousLastPracticedAt = deck.LastPracticedAt;

        if (session.Mode == PracticeMode.DueCards)
        {
            card.ReviewInterval =
                SpacedRepetitionScheduler.CalculateNextInterval(
                    card.ReviewInterval, rating);

            card.NextReviewAt = now.Add(card.ReviewInterval);
        }

        deck.LastPracticedAt = now;

        session.Reviews.Add(new CardReview
        {
            CardId = card.Id,
            Rating = rating
        });

        session.IsAnswerRevealed = false;

        bool isCompleted =
            session.Reviews.Count == session.CardIds.Count;

        PracticeSession? previousPendingResults = PendingResultsSession;

        if (isCompleted)
        {
            session.IsEnded = true;
            _activePracticeSession = null;
            PendingResultsSession = session;
        }

        if (!TryCommitChange(() =>
        {
            card.ReviewInterval = previousInterval;
            card.NextReviewAt = previousNextReviewAt;
            deck.LastPracticedAt = previousLastPracticedAt;

            session.Reviews.RemoveAt(session.Reviews.Count - 1);
            session.IsAnswerRevealed = true;
            session.IsEnded = false;

            _activePracticeSession = session;
            PendingResultsSession = previousPendingResults;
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

        PracticeSession? previousPendingResults = PendingResultsSession;

        session.IsEnded = true;
        _activePracticeSession = null;
        PendingResultsSession = session;

        if (!TryCommitChange(() =>
        {
            session.IsEnded = false;
            _activePracticeSession = session;
            PendingResultsSession = previousPendingResults;
        },
        decksChanged: false,
        practiceChanged: true))
        {
            return PracticeOperationResult.PersistenceFailed;
        }

        endedSession = session;

        return PracticeOperationResult.Success;
    }

    public bool IsDeckInActivePractice(Guid deckId)
    {
        PracticeSession? session = _activePracticeSession;

        if (session is null)
            return false;

        if (session.DeckId.HasValue)
            return session.DeckId == deckId;

        Deck? deck = FindDeck(deckId);

        return deck is not null &&
            deck.Cards.Any(card => session.CardIds.Contains(card.Id));
    }

    public bool IsCardInActivePractice(Guid deckId, Guid cardId)
    {
        PracticeSession? session = _activePracticeSession;

        return session is not null &&
            (!session.DeckId.HasValue || session.DeckId == deckId) &&
            session.CardIds.Contains(cardId) &&
            FindCard(deckId, cardId) is not null;
    }

    private PracticeOperationResult StartPracticeCore(
        Guid? deckId,
        PracticeMode mode)
    {
        if (HasActivePractice)
            return PracticeOperationResult.SessionAlreadyActive;

        if (!Enum.IsDefined(mode) ||
            (deckId is null && mode != PracticeMode.DueCards))
        {
            return PracticeOperationResult.InvalidMode;
        }

        IEnumerable<Flashcard> cards;
        string deckName = string.Empty;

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
        }

        DateTime now = DateTime.UtcNow;

        if (mode == PracticeMode.DueCards)
            cards = cards.Where(card => card.NextReviewAt <= now);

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

    private static void ValidateLoadedPracticeSession(
        StudyDeckData data)
    {
        PracticeSession? session = data.ActivePracticeSession;

        if (session is null)
            return;

        if (session.Id == Guid.Empty ||
            session.IsEnded ||
            !Enum.IsDefined(session.Mode) ||
            session.CardIds is not { Count: > 0 } ||
            session.Reviews is null ||
            session.Reviews.Count >= session.CardIds.Count ||
            (session.DeckId.HasValue &&
                string.IsNullOrWhiteSpace(session.DeckName)) ||
            (session.DeckId is null &&
                session.Mode != PracticeMode.DueCards))
        {
            throw new InvalidDataException(
                "The stored practice session is invalid.");
        }

        HashSet<Guid> validCardIds = data.Decks
            .Where(deck =>
                !deck.IsArchived &&
                (!session.DeckId.HasValue || deck.Id == session.DeckId))
            .SelectMany(deck => deck.Cards)
            .Select(card => card.Id)
            .ToHashSet();

        HashSet<Guid> sessionCardIds = [];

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

    private void OnPracticeChanged()
    {
        PracticeChanged?.Invoke(this, EventArgs.Empty);
    }
}