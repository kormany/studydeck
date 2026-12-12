namespace StudyDeck.Persistence.Entities;
public class Flashcard
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime NextReviewAt { get; set; } = DateTime.UtcNow;

    public TimeSpan ReviewInterval { get; set; } = TimeSpan.Zero;
}