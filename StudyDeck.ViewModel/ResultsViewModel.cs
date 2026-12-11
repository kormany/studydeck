using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.ViewModel;

public class ResultsViewModel
{
    private readonly PracticeStatistics _statistics;

    public PracticeSession Session { get; }

    public string DeckName =>
        Session.DeckId.HasValue
            ? Session.DeckName
            : "Daily review";

    public bool IsCompleted => _statistics.IsCompleted;

    public string Title => IsCompleted
        ? "Practice completed!"
        : "Practice ended";

    public string ReviewedCardsText =>
        $"{_statistics.ReviewedCount} / {_statistics.TotalCount}";

    public string RecallRateText => _statistics.ReviewedCount == 0
        ? "N/A"
        : $"{_statistics.RecallRate:P0}";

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

    public ResultsViewModel(PracticeSession session)
    {
        Session = session;
        _statistics = new PracticeStatistics(session);
    }
}