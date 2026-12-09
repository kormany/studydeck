namespace StudyDeck.Model.Practice;

public enum PracticeOperationResult
{
    Success,
    DeckNotFound,
    DeckArchived,
    NoCardsAvailable,
    SessionAlreadyActive,
    NoActiveSession,
    CardNotFound,
    InvalidCard,
    InvalidRating,
    InvalidMode,
    AnswerNotRevealed,
    PersistenceFailed
}