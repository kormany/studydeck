namespace StudyDeck.Model;

public enum DeckOperationResult
{
    Success,
    EmptyName,
    DuplicateName,
    DeckNotFound,
    PersistenceFailed,
    PracticeInProgress
}