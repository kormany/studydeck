namespace StudyDeck.Persistence.Entities;

public class StudyDeckData
{
    public required List<Deck> Decks { get; set; }

    public PracticeSession? ActivePracticeSession { get; set; }

    public Guid DataVersion { get; set; }

    public PracticeSession? PendingResultsSession { get; set; }
}