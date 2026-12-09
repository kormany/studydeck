namespace StudyDeck.Model;

public enum CardOperationResult
{
    Success,
    EmptyQuestion,
    EmptyAnswer,
    DuplicateCard,
    DeckNotFound,
    CardNotFound,
    PersistenceFailed,
    PracticeInProgress
}