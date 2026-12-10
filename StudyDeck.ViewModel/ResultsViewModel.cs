using StudyDeck.Persistence.Entities;
using StudyDeck.Model.Practice;

namespace StudyDeck.ViewModel;

public class ResultsViewModel : BindingSource
{
    private readonly PracticeSession _session;
    private readonly PracticeStatistics _statistics;

    public string DeckName => _session.DeckName;
    public PracticeSession Session => _session;

    public string ModeText =>
        _session.Mode == PracticeMode.DueCards
            ? "Due cards"
            : "All cards";

    public bool IsCompleted => _statistics.IsCompleted;

    public string Title => IsCompleted
        ? "Practice completed!"
        : "Practice ended";

    public int TotalCount => _statistics.TotalCount;

    public int ReviewedCount => _statistics.ReviewedCount;

    public string ReviewedCardsText =>
        $"{ReviewedCount} / {TotalCount}";

    public string RecallRateText => ReviewedCount == 0
        ? "N/A"
        : $"{_statistics.RecallRate:P0}";

    public string DurationText =>
        FormatDuration(_statistics.Duration);

    public string AverageDurationText => ReviewedCount == 0
        ? "N/A"
        : FormatDuration(_statistics.AverageDuration);

    public int AgainCount => _statistics.AgainCount;

    public int HardCount => _statistics.HardCount;

    public int GoodCount => _statistics.GoodCount;

    public int EasyCount => _statistics.EasyCount;

    public double AgainRatio =>
        _statistics.GetRatingRatio(AgainCount);

    public double HardRatio =>
        _statistics.GetRatingRatio(HardCount);

    public double GoodRatio =>
        _statistics.GetRatingRatio(GoodCount);

    public double EasyRatio =>
        _statistics.GetRatingRatio(EasyCount);

    public string ScheduleMessage
    {
        get
        {
            if (ReviewedCount == 0)
                return "No flashcards were reviewed.";

            return _session.Mode == PracticeMode.DueCards
                ? "Review schedule updated."
                : "Review schedule unchanged.";
        }
    }

    public ResultsViewModel(PracticeSession session)
    {
        _session = session;
        _statistics = new PracticeStatistics(session);
    }

    private string FormatDuration(TimeSpan duration)
    {
        if (duration.TotalDays >= 1)
        {
            return $"{duration.Days}d " +
                $"{duration.Hours}h " +
                $"{duration.Minutes}m";
        }

        if (duration.TotalHours >= 1)
            return $"{duration.Hours}h {duration.Minutes}m";

        if (duration.TotalMinutes >= 1)
            return $"{duration.Minutes}m {duration.Seconds}s";

        return $"{duration.TotalSeconds:0.#}s";
    }
}