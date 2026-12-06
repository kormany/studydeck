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

    private Deck? FindDeck(Guid deckId)
    {
        return _decks.FirstOrDefault(deck => deck.Id == deckId);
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

    private void OnDecksChanged()
    {
        DecksChanged?.Invoke(this, EventArgs.Empty);
    }
}