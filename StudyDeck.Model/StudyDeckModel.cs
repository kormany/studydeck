using StudyDeck.Model.Entities;

namespace StudyDeck.Model;

public class StudyDeckModel
{
    private readonly IStudyDeckPersistence _persistence;
    private readonly List<Deck> _decks;

    public StudyDeckModel(IStudyDeckPersistence persistence)
    {
        _persistence = persistence;

        StudyDeckData data = _persistence.Load();

        ValidateLoadedData(data);

        _decks = data.Decks;
    }

    public IReadOnlyList<Deck> Decks => _decks;

    public event EventHandler? DecksChanged;

    public DeckOperationResult AddDeck(string? name)
    {
        name = name?.Trim() ?? string.Empty;

        DeckOperationResult result = ValidateDeckName(name);

        if (result != DeckOperationResult.Success)
            return result;

        DateTime now = DateTime.UtcNow;

        Deck deck = new()
        {
            Name = name,
            CreatedAt = now,
            UpdatedAt = now
        };

        _decks.Add(deck);

        if (!TryCommitChange(() => _decks.Remove(deck)))
            return DeckOperationResult.PersistenceFailed;

        return DeckOperationResult.Success;
    }

    public DeckOperationResult RenameDeck(
    Guid deckId,
    string? name)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return DeckOperationResult.DeckNotFound;

        name = name?.Trim() ?? string.Empty;

        DeckOperationResult result =
            ValidateDeckName(name, deckId);

        if (result != DeckOperationResult.Success)
            return result;

        if (deck.Name == name)
            return DeckOperationResult.Success;

        string previousName = deck.Name;
        DateTime previousUpdatedAt = deck.UpdatedAt;

        deck.Name = name;
        deck.UpdatedAt = DateTime.UtcNow;

        if (!TryCommitChange(() =>
        {
            deck.Name = previousName;
            deck.UpdatedAt = previousUpdatedAt;
        }))
        {
            return DeckOperationResult.PersistenceFailed;
        }

        return DeckOperationResult.Success;
    }

    public DeckOperationResult DeleteDeck(Guid deckId)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return DeckOperationResult.DeckNotFound;

        int index = _decks.IndexOf(deck);

        _decks.RemoveAt(index);

        if (!TryCommitChange(() => _decks.Insert(index, deck)))
            return DeckOperationResult.PersistenceFailed;

        return DeckOperationResult.Success;
    }

    public DeckOperationResult SetDeckArchived(
    Guid deckId,
    bool isArchived)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return DeckOperationResult.DeckNotFound;

        if (deck.IsArchived == isArchived)
            return DeckOperationResult.Success;

        bool previousIsArchived = deck.IsArchived;
        DateTime previousUpdatedAt = deck.UpdatedAt;

        deck.IsArchived = isArchived;
        deck.UpdatedAt = DateTime.UtcNow;

        if (!TryCommitChange(() =>
        {
            deck.IsArchived = previousIsArchived;
            deck.UpdatedAt = previousUpdatedAt;
        }))
        {
            return DeckOperationResult.PersistenceFailed;
        }

        return DeckOperationResult.Success;
    }

    public CardOperationResult AddCard(
    Guid deckId,
    string? question,
    string? answer)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return CardOperationResult.DeckNotFound;

        question = question?.Trim() ?? string.Empty;
        answer = answer?.Trim() ?? string.Empty;

        CardOperationResult result =
            ValidateCard(deck, question, answer);

        if (result != CardOperationResult.Success)
            return result;

        DateTime now = DateTime.UtcNow;
        DateTime previousUpdatedAt = deck.UpdatedAt;

        Flashcard card = new()
        {
            Question = question,
            Answer = answer,
            CreatedAt = now,
            UpdatedAt = now,
            NextReviewAt = now,
            ReviewInterval = TimeSpan.Zero
        };

        deck.Cards.Add(card);
        deck.UpdatedAt = now;

        if (!TryCommitChange(() =>
        {
            deck.Cards.Remove(card);
            deck.UpdatedAt = previousUpdatedAt;
        }))
        {
            return CardOperationResult.PersistenceFailed;
        }

        return CardOperationResult.Success;
    }

    public CardOperationResult UpdateCard(
    Guid deckId,
    Guid cardId,
    string? question,
    string? answer)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return CardOperationResult.DeckNotFound;

        Flashcard? card = deck.Cards
            .FirstOrDefault(card => card.Id == cardId);

        if (card is null)
            return CardOperationResult.CardNotFound;

        question = question?.Trim() ?? string.Empty;
        answer = answer?.Trim() ?? string.Empty;

        CardOperationResult result =
            ValidateCard(deck, question, answer, cardId);

        if (result != CardOperationResult.Success)
            return result;

        if (card.Question == question && card.Answer == answer)
            return CardOperationResult.Success;

        string previousQuestion = card.Question;
        string previousAnswer = card.Answer;

        DateTime previousCardUpdatedAt = card.UpdatedAt;
        DateTime previousDeckUpdatedAt = deck.UpdatedAt;
        DateTime previousNextReviewAt = card.NextReviewAt;

        TimeSpan previousReviewInterval = card.ReviewInterval;

        DateTime now = DateTime.UtcNow;

        card.Question = question;
        card.Answer = answer;
        card.UpdatedAt = now;
        card.NextReviewAt = now;
        card.ReviewInterval = TimeSpan.Zero;

        deck.UpdatedAt = now;

        if (!TryCommitChange(() =>
        {
            card.Question = previousQuestion;
            card.Answer = previousAnswer;
            card.UpdatedAt = previousCardUpdatedAt;
            card.NextReviewAt = previousNextReviewAt;
            card.ReviewInterval = previousReviewInterval;

            deck.UpdatedAt = previousDeckUpdatedAt;
        }))
        {
            return CardOperationResult.PersistenceFailed;
        }

        return CardOperationResult.Success;
    }

    public CardOperationResult DeleteCard(
    Guid deckId,
    Guid cardId)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return CardOperationResult.DeckNotFound;

        Flashcard? card = deck.Cards
            .FirstOrDefault(card => card.Id == cardId);

        if (card is null)
            return CardOperationResult.CardNotFound;

        int index = deck.Cards.IndexOf(card);
        DateTime previousUpdatedAt = deck.UpdatedAt;

        deck.Cards.RemoveAt(index);
        deck.UpdatedAt = DateTime.UtcNow;

        if (!TryCommitChange(() =>
        {
            deck.Cards.Insert(index, card);
            deck.UpdatedAt = previousUpdatedAt;
        }))
        {
            return CardOperationResult.PersistenceFailed;
        }

        return CardOperationResult.Success;
    }

    public Deck? FindDeck(Guid deckId)
    {
        return _decks.FirstOrDefault(deck => deck.Id == deckId);
    }

    public Flashcard? FindCard(Guid deckId, Guid cardId)
    {
        return FindDeck(deckId)?.Cards
            .FirstOrDefault(card => card.Id == cardId);
    }

    private DeckOperationResult ValidateDeckName(
        string name, Guid? excludedDeckId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return DeckOperationResult.EmptyName;

        bool nameExists = _decks.Any(deck =>
            deck.Id != excludedDeckId &&
            string.Equals(deck.Name, name, StringComparison.OrdinalIgnoreCase));

        if (nameExists)
            return DeckOperationResult.DuplicateName;

        return DeckOperationResult.Success;
    }

    private CardOperationResult ValidateCard(
        Deck deck,
        string question,
        string answer,
        Guid? excludedCardId = null)
    {
        if (string.IsNullOrWhiteSpace(question))
            return CardOperationResult.EmptyQuestion;

        if (string.IsNullOrWhiteSpace(answer))
            return CardOperationResult.EmptyAnswer;

        bool isDuplicate = deck.Cards.Any(card =>
            card.Id != excludedCardId &&
            card.Question == question &&
            card.Answer == answer);

        if (isDuplicate)
            return CardOperationResult.DuplicateCard;

        return CardOperationResult.Success;
    }

    private void OnDecksChanged()
    {
        DecksChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool TryCommitChange(Action rollback)
    {
        try
        {
            StudyDeckData data = new()
            {
                Decks = _decks
            };

            _persistence.Save(data);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            rollback();

            return false;
        }

        OnDecksChanged();

        return true;
    }

    private void ValidateLoadedData(StudyDeckData data)
    {
        HashSet<Guid> deckIds = new();
        HashSet<Guid> cardIds = new();

        HashSet<string> deckNames =
            new(StringComparer.OrdinalIgnoreCase);

        foreach (Deck deck in data.Decks)
        {
            if (deck is null ||
                deck.Id == Guid.Empty ||
                string.IsNullOrWhiteSpace(deck.Name) ||
                deck.Cards is null ||
                !deckIds.Add(deck.Id) ||
                !deckNames.Add(deck.Name))
            {
                throw new InvalidDataException(
                    "The stored deck data is invalid.");
            }

            HashSet<(string, string)> cardContents = new();

            foreach (Flashcard card in deck.Cards)
            {
                if (card is null ||
                    card.Id == Guid.Empty ||
                    string.IsNullOrWhiteSpace(card.Question) ||
                    string.IsNullOrWhiteSpace(card.Answer) ||
                    !cardIds.Add(card.Id) ||
                    !cardContents.Add((card.Question, card.Answer)))
                {
                    throw new InvalidDataException(
                        "The stored flashcard data is invalid.");
                }
            }
        }
    }
}