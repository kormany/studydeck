using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model.Practice;

public class PracticeStatistics
{
    public int TotalCount { get; }

    public int ReviewedCount { get; }

    public int AgainCount { get; }

    public int HardCount { get; }

    public int GoodCount { get; }

    public int EasyCount { get; }

    public int SuccessfulCount =>
        HardCount + GoodCount + EasyCount;

    public bool IsCompleted =>
        TotalCount > 0 && ReviewedCount == TotalCount;

    public double RecallRate =>
        GetRatingRatio(SuccessfulCount);

    public TimeSpan Duration { get; }

    public TimeSpan AverageDuration => ReviewedCount == 0
        ? TimeSpan.Zero
        : TimeSpan.FromSeconds(
            Duration.TotalSeconds / ReviewedCount);

    public PracticeStatistics(PracticeSession session)
    {
        TotalCount = session.CardIds.Count;
        ReviewedCount = session.Reviews.Count;

        AgainCount = session.Reviews.Count(
            review => review.Rating == ReviewRating.Again);

        HardCount = session.Reviews.Count(
            review => review.Rating == ReviewRating.Hard);

        GoodCount = session.Reviews.Count(
            review => review.Rating == ReviewRating.Good);

        EasyCount = session.Reviews.Count(
            review => review.Rating == ReviewRating.Easy);

        DateTime endedAt = session.EndedAt ?? DateTime.UtcNow;

        Duration = endedAt >= session.StartedAt
            ? endedAt - session.StartedAt
            : TimeSpan.Zero;
    }

    public double GetRatingRatio(int count)
    {
        return ReviewedCount == 0
            ? 0
            : (double)count / ReviewedCount;
    }
}