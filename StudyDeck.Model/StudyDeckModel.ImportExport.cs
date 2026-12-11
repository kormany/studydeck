using StudyDeck.Model.Import;
using StudyDeck.Persistence.Entities;
using StudyDeck.Persistence.Import;

namespace StudyDeck.Model;

public partial class StudyDeckModel
{
    public ImportResult ValidateImport(
        DeckImportData? data,
        Guid? deckId = null)
    {
        if (data is null)
            return new(ImportOperationResult.InvalidData);

        Deck? existingDeck = null;

        if (deckId is Guid id)
        {
            existingDeck = FindDeck(id);

            if (existingDeck is null)
                return new(ImportOperationResult.DeckNotFound);
        }
        else
        {
            string name = data.Name?.Trim() ?? string.Empty;

            DeckOperationResult nameResult = ValidateDeckName(name);

            if (nameResult == DeckOperationResult.EmptyName)
                return new(ImportOperationResult.EmptyName);

            if (nameResult == DeckOperationResult.DuplicateName)
                return new(ImportOperationResult.DuplicateName);
        }

        if (data.Cards is null || data.Cards.Count == 0)
            return new(ImportOperationResult.NoCards);

        HashSet<(string Question, string Answer)> cardContents = [];

        if (existingDeck is not null)
        {
            foreach (Flashcard card in existingDeck.Cards)
                cardContents.Add((card.Question, card.Answer));
        }

        for (int i = 0; i < data.Cards.Count; i++)
        {
            CardImportData? card = data.Cards[i];

            if (card is null)
                return new(ImportOperationResult.InvalidCard, i + 1);

            string question = card.Question?.Trim() ?? string.Empty;
            string answer = card.Answer?.Trim() ?? string.Empty;

            CardOperationResult result = ValidateCardContent(
                question, answer);

            if (result == CardOperationResult.EmptyQuestion)
                return new(ImportOperationResult.EmptyQuestion, i + 1);

            if (result == CardOperationResult.EmptyAnswer)
                return new(ImportOperationResult.EmptyAnswer, i + 1);

            if (!cardContents.Add((question, answer)))
                return new(ImportOperationResult.DuplicateCard, i + 1);
        }

        return new(ImportOperationResult.Success);
    }

    public ImportResult ImportDeck(
        DeckImportData? data,
        Guid? deckId = null)
    {
        ImportResult result = ValidateImport(data, deckId);

        if (result.Status != ImportOperationResult.Success)
            return result;

        DateTime now = DateTime.UtcNow;

        List<Flashcard> cards = data!.Cards!
            .Select(card => CreateCard(
                card!.Question!.Trim(),
                card.Answer!.Trim(),
                now))
            .ToList();

        if (deckId is Guid id)
            return ImportIntoExistingDeck(id, cards, now);

        Deck deck = CreateDeck(data.Name!.Trim(), now, cards);

        _decks.Add(deck);

        if (!TryCommitChange(() => _decks.Remove(deck)))
            return new(ImportOperationResult.PersistenceFailed);

        return new(ImportOperationResult.Success);
    }

    public DeckImportData? GetDeckExportData(Guid deckId)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return null;

        List<CardImportData?> cards = [];

        foreach (Flashcard card in deck.Cards)
        {
            cards.Add(new CardImportData
            {
                Question = card.Question,
                Answer = card.Answer
            });
        }

        return new DeckImportData
        {
            Name = deck.Name,
            Cards = cards
        };
    }

    private ImportResult ImportIntoExistingDeck(
        Guid deckId,
        List<Flashcard> cards,
        DateTime now)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return new(ImportOperationResult.DeckNotFound);

        int previousCardCount = deck.Cards.Count;
        DateTime previousUpdatedAt = deck.UpdatedAt;

        deck.Cards.AddRange(cards);
        deck.UpdatedAt = now;

        if (!TryCommitChange(() =>
        {
            deck.Cards.RemoveRange(previousCardCount, cards.Count);
            deck.UpdatedAt = previousUpdatedAt;
        }))
        {
            return new(ImportOperationResult.PersistenceFailed);
        }

        return new(ImportOperationResult.Success);
    }
}