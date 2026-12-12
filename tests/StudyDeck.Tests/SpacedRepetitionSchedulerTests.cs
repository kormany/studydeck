using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Tests;

public class SpacedRepetitionSchedulerTests
{
    [Theory]
    [InlineData(ReviewRating.Again, 10)]
    [InlineData(ReviewRating.Hard, 720)]
    [InlineData(ReviewRating.Good, 1440)]
    [InlineData(ReviewRating.Easy, 4320)]
    public void NewCardReceivesMinimumInterval(ReviewRating rating, int minutes)
    {
        TimeSpan interval = SpacedRepetitionScheduler.CalculateNextInterval(TimeSpan.Zero, rating);

        Assert.Equal(TimeSpan.FromMinutes(minutes), interval);
    }

    [Theory]
    [InlineData(ReviewRating.Hard, 4800)]
    [InlineData(ReviewRating.Good, 8000)]
    [InlineData(ReviewRating.Easy, 12000)]
    public void EstablishedIntervalUsesRatingMultiplier(
    ReviewRating rating, int minutes)
    {
        TimeSpan interval =
            SpacedRepetitionScheduler.CalculateNextInterval(
                TimeSpan.FromMinutes(4000), rating);

        Assert.Equal(TimeSpan.FromMinutes(minutes), interval);
    }

    [Fact]
    public void AgainResetsEstablishedInterval()
    {
        TimeSpan interval = SpacedRepetitionScheduler.CalculateNextInterval(
            TimeSpan.FromDays(30), ReviewRating.Again);

        Assert.Equal(TimeSpan.FromMinutes(10), interval);
    }

    [Theory]
    [InlineData(ReviewRating.Hard)]
    [InlineData(ReviewRating.Good)]
    [InlineData(ReviewRating.Easy)]
    public void IntervalCannotExceedTwoWeeks(ReviewRating rating)
    {
        TimeSpan interval = SpacedRepetitionScheduler.CalculateNextInterval(
            TimeSpan.FromDays(14), rating);

        Assert.Equal(TimeSpan.FromDays(14), interval);
    }
}
