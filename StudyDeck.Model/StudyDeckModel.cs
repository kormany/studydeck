using StudyDeck.Model.Entities;

namespace StudyDeck.Model;

public class StudyDeckModel
{
    private readonly List<Deck> _decks = new();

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
        OnDecksChanged();

        return DeckOperationResult.Success;
    }

    public DeckOperationResult RenameDeck(Guid deckId, string? name)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return DeckOperationResult.DeckNotFound;

        name = name?.Trim() ?? string.Empty;

        DeckOperationResult result = ValidateDeckName(name, deckId);

        if (result != DeckOperationResult.Success)
            return result;

        if (deck.Name == name)
            return DeckOperationResult.Success;

        deck.Name = name;
        deck.UpdatedAt = DateTime.UtcNow;

        OnDecksChanged();

        return DeckOperationResult.Success;
    }

    public DeckOperationResult DeleteDeck(Guid deckId)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return DeckOperationResult.DeckNotFound;

        _decks.Remove(deck);
        OnDecksChanged();

        return DeckOperationResult.Success;
    }

    public DeckOperationResult SetDeckArchived(Guid deckId, bool isArchived)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return DeckOperationResult.DeckNotFound;

        if (deck.IsArchived == isArchived)
            return DeckOperationResult.Success;

        deck.IsArchived = isArchived;
        deck.UpdatedAt = DateTime.UtcNow;

        OnDecksChanged();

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

        CardOperationResult result = ValidateCard(
            deck, question, answer);

        if (result != CardOperationResult.Success)
            return result;

        DateTime now = DateTime.UtcNow;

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

        OnDecksChanged();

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

        CardOperationResult result = ValidateCard(
            deck, question, answer, cardId);

        if (result != CardOperationResult.Success)
            return result;

        if (card.Question == question && card.Answer == answer)
            return CardOperationResult.Success;

        DateTime now = DateTime.UtcNow;

        card.Question = question;
        card.Answer = answer;
        card.UpdatedAt = now;
        card.NextReviewAt = now;
        card.ReviewInterval = TimeSpan.Zero;

        deck.UpdatedAt = now;

        OnDecksChanged();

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

        deck.Cards.Remove(card);
        deck.UpdatedAt = DateTime.UtcNow;

        OnDecksChanged();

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
}