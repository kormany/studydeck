using StudyDeck.Model;
using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.ViewModel;

public record RecentDeckItem(
    Guid Id,
    string Name,
    string LastPracticedText);

public class HomeViewModel : BindingSource
{
    private readonly StudyDeckModel _model;
    private readonly INavigationSystem _navigation;

    private HomeStatistics _statistics;

    public int ActiveDeckCount => _statistics.ActiveDeckCount;

    public int CardCount => _statistics.CardCount;

    public int DueCardCount => _statistics.DueCardCount;

    public string DueDecksText => _statistics.DueDeckCount switch
    {
        0 => "No cards due for review",
        1 => "Across 1 deck",
        _ => $"Across {_statistics.DueDeckCount} decks"
    };

    public IReadOnlyList<DeckSummary> DueDecks =>
        _statistics.DueDecks;

    public IReadOnlyList<RecentDeckItem> RecentlyPracticedDecks
    {
        get;
        private set;
    } = [];

    public bool HasDueDecks => DueDecks.Count > 0;

    public bool HasRecentlyPracticedDecks =>
        RecentlyPracticedDecks.Count > 0;

    public bool HasActivePractice => _model.HasActivePractice;

    public bool CanStartAllDuePractice =>
        DueCardCount > 0 && !HasActivePractice;

    public string ActiveDeckName
    {
        get
        {
            PracticeSession? session = _model.ActivePracticeSession;

            if (session is null)
                return string.Empty;

            return session.DeckId is Guid deckId
                ? _model.FindDeck(deckId)?.Name ?? session.DeckName
                : "Daily review";
        }
    }

    public double PracticeProgress
    {
        get
        {
            PracticeSession? session = _model.ActivePracticeSession;

            if (session is null || session.CardIds.Count == 0)
                return 0;

            return (double)session.Reviews.Count / session.CardIds.Count;
        }
    }

    public string PracticeProgressText
    {
        get
        {
            PracticeSession? session = _model.ActivePracticeSession;

            return session is null
                ? string.Empty
                : $"{session.Reviews.Count} of {session.CardIds.Count} cards reviewed";
        }
    }

    public HomeViewModel(
        StudyDeckModel model,
        INavigationSystem navigation)
    {
        _model = model;
        _navigation = navigation;

        _statistics = _model.GetHomeStatistics();
        RefreshRecentDecks();
    }

    public Task OpenDecksAsync()
    {
        return _navigation.OpenDecksAsync();
    }

    public Task OpenDeckAsync(Guid deckId)
    {
        return _navigation.OpenDeckDetailsAsync(deckId);
    }

    public Task OpenSettingsAsync()
    {
        return _navigation.OpenSettingsAsync();
    }

    public Task ContinuePracticeAsync()
    {
        return HasActivePractice
            ? _navigation.OpenPracticeAsync()
            : Task.CompletedTask;
    }

    public async Task<PracticeOperationResult> StartAllDuePracticeAsync()
    {
        PracticeOperationResult result = _model.StartAllDuePractice();

        Refresh();

        if (result == PracticeOperationResult.Success)
            await _navigation.OpenPracticeAsync();

        return result;
    }

    public void Refresh()
    {
        _statistics = _model.GetHomeStatistics();

        RefreshRecentDecks();

        OnPropertyChanged(string.Empty);
    }

    private void RefreshRecentDecks()
    {
        DateTime today = DateTime.Today;

        RecentlyPracticedDecks = _statistics.RecentlyPracticedDecks
            .Select(deck => new RecentDeckItem(
                deck.Id,
                deck.Name,
                FormatLastPracticed(deck.LastPracticedAt, today)))
            .ToList();
    }

    private static string FormatLastPracticed(
        DateTime? lastPracticedAt,
        DateTime today)
    {
        if (!lastPracticedAt.HasValue)
            return string.Empty;

        DateTime practiceDate =
            lastPracticedAt.Value.ToLocalTime().Date;

        int days = (today - practiceDate).Days;

        return days switch
        {
            <= 0 => "Today",
            1 => "Yesterday",
            _ => $"{days} days ago"
        };
    }
}