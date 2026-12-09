using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model.Practice;

public static class SpacedRepetitionScheduler
{
    private const double MaximumIntervalMinutes = 365 * 24 * 60;

    public static TimeSpan CalculateNextInterval(
        TimeSpan currentInterval,
        ReviewRating rating)
    {
        if (currentInterval < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(
                nameof(currentInterval));

        double currentMinutes = currentInterval.TotalMinutes;

        double nextMinutes = rating switch
        {
            ReviewRating.Again => 10,

            ReviewRating.Hard =>
                Math.Max(12 * 60, currentMinutes * 1.2),

            ReviewRating.Good =>
                Math.Max(24 * 60, currentMinutes * 2),

            ReviewRating.Easy =>
                Math.Max(3 * 24 * 60, currentMinutes * 3),

            _ => throw new ArgumentOutOfRangeException(
                nameof(rating))
        };

        nextMinutes = Math.Min(
            nextMinutes, MaximumIntervalMinutes);

        return TimeSpan.FromMinutes(nextMinutes);
    }
}