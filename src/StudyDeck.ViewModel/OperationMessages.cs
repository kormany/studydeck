using StudyDeck.Model;
using StudyDeck.Model.Import;
using StudyDeck.Model.Practice;

namespace StudyDeck.ViewModel;

public static class OperationMessages
{
    public static string GetMessage(DeckOperationResult result)
    {
        return result switch
        {
            DeckOperationResult.Success =>
                string.Empty,

            DeckOperationResult.EmptyName =>
                "The deck name cannot be empty.",

            DeckOperationResult.DuplicateName =>
                "A deck with this name already exists.",

            DeckOperationResult.DeckNotFound =>
                "The selected deck no longer exists.",

            DeckOperationResult.PracticeInProgress =>
                "End the active practice session before modifying this deck.",

            DeckOperationResult.PersistenceFailed =>
                "The deck changes could not be saved.",

            _ => "An unexpected deck error occurred."
        };
    }

    public static string GetMessage(CardOperationResult result)
    {
        return result switch
        {
            CardOperationResult.Success =>
                string.Empty,

            CardOperationResult.EmptyQuestion =>
                "The question cannot be empty.",

            CardOperationResult.EmptyAnswer =>
                "The answer cannot be empty.",

            CardOperationResult.DuplicateCard =>
                "An identical flashcard already exists in this deck.",

            CardOperationResult.DeckNotFound =>
                "The selected deck no longer exists.",

            CardOperationResult.CardNotFound =>
                "The selected flashcard no longer exists.",

            CardOperationResult.PracticeInProgress =>
                "End the active practice session before modifying this flashcard.",

            CardOperationResult.PersistenceFailed =>
                "The flashcard changes could not be saved.",

            _ => "An unexpected flashcard error occurred."
        };
    }

    public static string GetMessage(PracticeOperationResult result)
    {
        return result switch
        {
            PracticeOperationResult.Success =>
                string.Empty,

            PracticeOperationResult.DeckNotFound =>
                "The selected deck no longer exists.",

            PracticeOperationResult.DeckArchived =>
                "Archived decks cannot be practiced.",

            PracticeOperationResult.NoCardsAvailable =>
                "There are no flashcards available for practice.",

            PracticeOperationResult.SessionAlreadyActive =>
                "Another practice session is already active.",

            PracticeOperationResult.NoActiveSession =>
                "There is no active practice session.",

            PracticeOperationResult.CardNotFound =>
                "The current flashcard could not be found.",

            PracticeOperationResult.InvalidCard =>
                "The selected flashcard is invalid.",

            PracticeOperationResult.InvalidRating =>
                "The selected rating is invalid.",

            PracticeOperationResult.InvalidMode =>
                "The selected practice mode is invalid.",

            PracticeOperationResult.AnswerNotRevealed =>
                "Reveal the answer before rating the flashcard.",

            PracticeOperationResult.PersistenceFailed =>
                "The practice progress could not be saved.",

            _ => "An unexpected practice error occurred."
        };
    }

    public static string GetMessage(ImportResult result)
    {
        string message = result.Status switch
        {
            ImportOperationResult.Success =>
                string.Empty,

            ImportOperationResult.InvalidData =>
                "The import data is invalid.",

            ImportOperationResult.EmptyName =>
                "The deck name cannot be empty.",

            ImportOperationResult.DuplicateName =>
                "A deck with this name already exists.",

            ImportOperationResult.DeckNotFound =>
                "The selected deck no longer exists.",

            ImportOperationResult.NoCards =>
                "The import must contain at least one flashcard.",

            ImportOperationResult.InvalidCard =>
                "The flashcard is invalid.",

            ImportOperationResult.EmptyQuestion =>
                "The question cannot be empty.",

            ImportOperationResult.EmptyAnswer =>
                "The answer cannot be empty.",

            ImportOperationResult.DuplicateCard =>
                "An identical flashcard already exists in this deck.",

            ImportOperationResult.PersistenceFailed =>
                "The imported flashcards could not be saved.",

            _ => "An unexpected import error occurred."
        };

        return result.CardNumber.HasValue
            ? $"Card {result.CardNumber.Value}: {message}"
            : message;
    }
}