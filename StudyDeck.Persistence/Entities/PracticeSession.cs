namespace StudyDeck.Persistence.Entities;

public class PracticeSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? DeckId { get; set; }

    public string DeckName { get; set; } = string.Empty;

    public PracticeMode Mode { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime? EndedAt { get; set; }

    public List<Guid> CardIds { get; set; } = new();

    public List<CardReview> Reviews { get; set; } = new();

    public bool IsAnswerRevealed { get; set; }
}