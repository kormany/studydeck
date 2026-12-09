namespace StudyDeck.Model.Entities;

public class CardReview
{
    public Guid CardId { get; set; }

    public ReviewRating Rating { get; set; }

    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;
}