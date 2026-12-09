namespace StudyDeck.Model.Import;

public enum ImportOperationResult
{
    Success,
    InvalidData,
    EmptyName,
    DuplicateName,
    DeckNotFound,
    NoCards,
    InvalidCard,
    EmptyQuestion,
    EmptyAnswer,
    DuplicateCard,
    PersistenceFailed
}