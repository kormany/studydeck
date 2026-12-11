using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model;

public partial class StudyDeckModel
{
    private static void ValidateLoadedData(StudyDeckData data)
    {
        if (data.Decks is null)
            throw new InvalidDataException(
                "The stored application data is invalid.");

        HashSet<Guid> deckIds = [];
        HashSet<Guid> cardIds = [];

        HashSet<string> deckNames =
            new(StringComparer.OrdinalIgnoreCase);

        foreach (Deck deck in data.Decks)
        {
            if (deck is null ||
                deck.Id == Guid.Empty ||
                string.IsNullOrWhiteSpace(deck.Name) ||
                deck.Name != deck.Name.Trim() ||
                deck.Cards is null ||
                !deckIds.Add(deck.Id) ||
                !deckNames.Add(deck.Name))
            {
                throw new InvalidDataException(
                    "The stored deck data is invalid.");
            }

            HashSet<(string Question, string Answer)> cardContents = [];

            foreach (Flashcard card in deck.Cards)
            {
                if (card is null ||
                    card.Id == Guid.Empty ||
                    ValidateCardContent(card.Question, card.Answer)
                        != CardOperationResult.Success ||
                    card.Question != card.Question.Trim() ||
                    card.Answer != card.Answer.Trim() ||
                    !cardIds.Add(card.Id) ||
                    !cardContents.Add((card.Question, card.Answer)) ||
                    card.ReviewInterval < TimeSpan.Zero ||
                    card.ReviewInterval > TimeSpan.FromDays(365))
                {
                    throw new InvalidDataException(
                        "The stored flashcard data is invalid.");
                }
            }
        }
    }
}