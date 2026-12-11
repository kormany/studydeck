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

    public int RecalledCount =>
        HardCount + GoodCount + EasyCount;

    public bool IsCompleted =>
        TotalCount > 0 && ReviewedCount == TotalCount;

    public double RecallRate =>
        GetRatingRatio(RecalledCount);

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
    }

    public double GetRatingRatio(int count)
    {
        return ReviewedCount == 0
            ? 0
            : (double)count / ReviewedCount;
    }
}