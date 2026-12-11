namespace StudyDeck.Persistence.Entities;

public class PracticeSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? DeckId { get; set; }

    public string DeckName { get; set; } = string.Empty;

    public PracticeMode Mode { get; set; }

    public List<Guid> CardIds { get; set; } = [];

    public List<CardReview> Reviews { get; set; } = [];

    public bool IsAnswerRevealed { get; set; }

    public bool IsEnded { get; set; }
}