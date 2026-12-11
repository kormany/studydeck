using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model;

public partial class StudyDeckModel
{
    public Deck? FindDeck(Guid deckId)
    {
        return _decks.FirstOrDefault(deck => deck.Id == deckId);
    }

    public DeckOperationResult AddDeck(string? name)
    {
        name = name?.Trim() ?? string.Empty;

        DeckOperationResult result = ValidateDeckName(name);

        if (result != DeckOperationResult.Success)
            return result;

        Deck deck = CreateDeck(name, DateTime.UtcNow);

        _decks.Add(deck);

        if (!TryCommitChange(() => _decks.Remove(deck)))
            return DeckOperationResult.PersistenceFailed;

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

        string previousName = deck.Name;
        DateTime previousUpdatedAt = deck.UpdatedAt;

        PracticeSession? session = _activePracticeSession?.DeckId == deckId
            ? _activePracticeSession
            : null;

        string previousSessionName = session?.DeckName ?? string.Empty;

        deck.Name = name;
        deck.UpdatedAt = DateTime.UtcNow;

        if (session is not null)
            session.DeckName = name;

        if (!TryCommitChange(() =>
        {
            deck.Name = previousName;
            deck.UpdatedAt = previousUpdatedAt;

            if (session is not null)
                session.DeckName = previousSessionName;
        }, practiceChanged: session is not null))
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

        if (IsDeckInActivePractice(deckId))
            return DeckOperationResult.PracticeInProgress;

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

        if (isArchived && IsDeckInActivePractice(deckId))
            return DeckOperationResult.PracticeInProgress;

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

    private DeckOperationResult ValidateDeckName(
        string name,
        Guid? excludedDeckId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return DeckOperationResult.EmptyName;

        bool nameExists = _decks.Any(deck =>
            deck.Id != excludedDeckId &&
            string.Equals(
                deck.Name,
                name,
                StringComparison.OrdinalIgnoreCase));

        if (nameExists)
            return DeckOperationResult.DuplicateName;

        return DeckOperationResult.Success;
    }

    private static Deck CreateDeck(
        string name,
        DateTime now,
        List<Flashcard>? cards = null)
    {
        return new Deck
        {
            Name = name,
            Cards = cards ?? [],
            CreatedAt = now,
            UpdatedAt = now
        };
    }
}
