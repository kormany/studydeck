using StudyDeck.Model;
using StudyDeck.Model.Practice;

namespace StudyDeck.ViewModel;

public class HomeViewModel : BindingSource
{
    private readonly StudyDeckModel _model;
    private HomeStatistics _statistics;
    private readonly INavigationSystem _navigation;

    public int ActiveDeckCount => _statistics.ActiveDeckCount;

    public int CardCount => _statistics.CardCount;

    public int DueCardCount => _statistics.DueCardCount;

    public int DueDeckCount => _statistics.DueDeckCount;

    public bool CanStartAllDuePractice =>
    DueCardCount > 0 && !HasActivePractice;

    public async Task<PracticeOperationResult> StartAllDuePracticeAsync()
    {
        PracticeOperationResult result = _model.StartAllDuePractice();

        Refresh();

        if (result == PracticeOperationResult.Success)
            await _navigation.OpenPracticeAsync();

        return result;
    }

    public string DueDecksText => DueDeckCount switch
    {
        0 => "No cards due for review",
        1 => "Across 1 deck",
        _ => $"Across {DueDeckCount} decks"
    };

    public IReadOnlyList<DeckSummary> DueDecks =>
        _statistics.DueDecks;

    public IReadOnlyList<DeckSummary> RecentlyPracticedDecks =>
        _statistics.RecentlyPracticedDecks
            .Select(deck => deck with
            {
                LastPracticedAt = deck.LastPracticedAt?.ToLocalTime()
            })
            .ToList();

    public bool HasDueDecks => DueDecks.Count > 0;

    public bool HasRecentlyPracticedDecks =>
        _statistics.RecentlyPracticedDecks.Count > 0;

    public bool HasActivePractice => _model.HasActivePractice;

    public string ActiveDeckName =>
        _model.ActivePracticeSession?.DeckName ?? string.Empty;

    public double PracticeProgress
    {
        get
        {
            var session = _model.ActivePracticeSession;

            if (session is null || session.CardIds.Count == 0)
                return 0;

            return (double)session.Reviews.Count / session.CardIds.Count;
        }
    }

    public string PracticeProgressText
    {
        get
        {
            var session = _model.ActivePracticeSession;

            if (session is null)
                return string.Empty;

            return $"{session.Reviews.Count} of {session.CardIds.Count} cards reviewed";
        }
    }

    public HomeViewModel(
    StudyDeckModel model,
    INavigationSystem navigation)
    {
        _model = model;
        _navigation = navigation;
        _statistics = _model.GetHomeStatistics();
    }

    public Task OpenDecksAsync() =>
    _navigation.OpenDecksAsync();

    public Task OpenDeckAsync(Guid deckId) =>
        _navigation.OpenDeckDetailsAsync(deckId);

    public Task OpenSettingsAsync() =>
    _navigation.OpenSettingsAsync();

    public Task ContinuePracticeAsync() =>
        HasActivePractice
            ? _navigation.OpenPracticeAsync()
            : Task.CompletedTask;

    public void Refresh()
    {
        _statistics = _model.GetHomeStatistics();

        OnPropertyChanged(nameof(ActiveDeckCount));
        OnPropertyChanged(nameof(CardCount));
        OnPropertyChanged(nameof(DueCardCount));
        OnPropertyChanged(nameof(DueDeckCount));
        OnPropertyChanged(nameof(DueDecksText));
        OnPropertyChanged(nameof(DueDecks));
        OnPropertyChanged(nameof(RecentlyPracticedDecks));
        OnPropertyChanged(nameof(HasDueDecks));
        OnPropertyChanged(nameof(HasRecentlyPracticedDecks));
        OnPropertyChanged(nameof(HasActivePractice));
        OnPropertyChanged(nameof(ActiveDeckName));
        OnPropertyChanged(nameof(PracticeProgress));
        OnPropertyChanged(nameof(PracticeProgressText));
        OnPropertyChanged(nameof(CanStartAllDuePractice));
    }
}