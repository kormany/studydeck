using System.Diagnostics;
using Microsoft.Maui.Dispatching;
using StudyDeck.Model;
using StudyDeck.Persistence;
using StudyDeck.Persistence.Entities;
using StudyDeck.ViewModel;
using StudyDeck.Views;

namespace StudyDeck;

public partial class App
{
    private bool _isRestoring;
    private IDispatcherTimer? _refreshTimer;

    private void RegisterLifecycleEvents(Window window)
    {
        _isRestoring = true;

        window.Created += OnWindowCreated;
        window.Activated += OnWindowActivated;
        window.Resumed += OnWindowActivated;
        window.Deactivated += OnWindowDeactivated;
        window.Stopped += OnWindowDeactivated;
        window.Destroying += OnWindowDestroying;

        if (_navigationPage is not null)
        {
            _navigationPage.IsEnabled = false;
            _navigationPage.Popped += OnNavigationChanged;
            _navigationPage.PoppedToRoot += OnNavigationChanged;
        }

        _refreshTimer = window.Dispatcher.CreateTimer();
        _refreshTimer.Interval = TimeSpan.FromSeconds(30);
        _refreshTimer.IsRepeating = true;
        _refreshTimer.Tick += OnRefreshTimerTick;
    }

    private async void OnWindowCreated(
        object? sender,
        EventArgs e)
    {
        try
        {
            await RestoreNavigationStateAsync();
        }
        catch (Exception exception) when (
            exception is IOException or
            UnauthorizedAccessException or
            InvalidDataException or
            InvalidOperationException)
        {
            Debug.WriteLine(exception);
        }
        finally
        {
            _isRestoring = false;

            if (_navigationPage is not null)
                _navigationPage.IsEnabled = true;

            RefreshVisiblePage();
            SaveNavigationState();
        }

        if (_model?.WasPracticeSessionDiscarded == true &&
            _navigationPage?.CurrentPage is Page page)
        {
            await page.DisplayAlertAsync(
                "Practice recovery",
                "The unfinished practice session could not be restored. " +
                "Your decks, flashcards and saved review schedules are still available.",
                "OK");
        }
    }

    private void OnWindowActivated(object? sender, EventArgs e)
    {
        RefreshVisiblePage();

        if (_refreshTimer is { IsRunning: false })
            _refreshTimer.Start();
    }

    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        _refreshTimer?.Stop();

        SaveNavigationState();
    }

    private void OnWindowDestroying(object? sender, EventArgs e)
    {
        SaveNavigationState();

        if (_refreshTimer is not null)
        {
            _refreshTimer.Stop();
            _refreshTimer.Tick -= OnRefreshTimerTick;
            _refreshTimer = null;
        }

        if (sender is Window window)
        {
            window.Created -= OnWindowCreated;
            window.Activated -= OnWindowActivated;
            window.Resumed -= OnWindowActivated;
            window.Deactivated -= OnWindowDeactivated;
            window.Stopped -= OnWindowDeactivated;
            window.Destroying -= OnWindowDestroying;
        }

        if (_navigationPage is not null)
        {
            _navigationPage.Popped -= OnNavigationChanged;
            _navigationPage.PoppedToRoot -= OnNavigationChanged;
        }
    }

    private void OnNavigationChanged(
        object? sender,
        NavigationEventArgs e)
    {
        SaveNavigationState();
        RefreshVisiblePage();
    }

    private void OnRefreshTimerTick(object? sender, EventArgs e)
    {
        RefreshVisiblePage();
    }

    private void RefreshVisiblePage()
    {
        if (_isRestoring || _isNavigating)
            return;

        switch (_navigationPage?.CurrentPage.BindingContext)
        {
            case HomeViewModel viewModel:
                viewModel.Refresh();
                break;

            case DeckDetailsViewModel viewModel:
                viewModel.RefreshPracticeState();
                break;
        }
    }

    private void SaveNavigationState()
    {
        if (_isRestoring ||
            _isNavigating ||
            _navigationPage is null ||
            _persistence is null)
        {
            return;
        }

        List<NavigatedPage> pages = [];

        foreach (Page page in
            _navigationPage.Navigation.NavigationStack.Skip(1))
        {
            NavigatedPage? state = GetPageState(page);

            if (state is null)
                break;

            pages.Add(state);
        }

        try
        {
            _persistence.SaveNavigationStack(pages);
            _model?.ClearPendingResults();
        }
        catch (Exception exception) when (
            exception is IOException or
            UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
        }
    }

    private NavigatedPage? GetPageState(Page page)
    {
        return page.BindingContext switch
        {
            DecksViewModel viewModel => new NavigatedPage
            {
                PageName = nameof(DecksPage),
                ShowArchived = viewModel.ShowArchived,
                SortOrder = (int)viewModel.SortOrder
            },

            DeckDetailsViewModel viewModel => new NavigatedPage
            {
                PageName = nameof(DeckDetailsPage),
                DeckId = viewModel.DeckId
            },

            CardEditorViewModel viewModel when !viewModel.IsSaved => new NavigatedPage
            {
                PageName = nameof(CardEditorPage),
                DataVersion = _model?.DataVersion ?? Guid.Empty,
                DeckId = viewModel.DeckId,
                CardId = viewModel.CardId,
                Question = viewModel.Question,
                Answer = viewModel.Answer
            },

            ImportViewModel viewModel when !viewModel.IsImported => new NavigatedPage
            {
                PageName = nameof(ImportPage),
                DataVersion = _model?.DataVersion ?? Guid.Empty,
                DeckId = viewModel.DeckId,
                JsonContent = viewModel.JsonContent,
                HasPreview = viewModel.HasPreview
            },

            PracticeViewModel when
                _model?.ActivePracticeSession is PracticeSession session
                => new NavigatedPage
                {
                    PageName = nameof(PracticePage),
                    SessionId = session.Id
                },

            PracticeViewModel when
                _model?.PendingResultsSession is PracticeSession pendingSession &&
                IsValidResultsSession(pendingSession)
                => new NavigatedPage
                {
                    PageName = nameof(ResultsPage),
                    ResultsSession = pendingSession
                },

            ResultsViewModel viewModel => new NavigatedPage
            {
                PageName = nameof(ResultsPage),
                ResultsSession = viewModel.Session
            },

            SettingsViewModel => new NavigatedPage
            {
                PageName = nameof(SettingsPage)
            },

            _ => null
        };
    }

    private async Task RestoreNavigationStateAsync()
    {
        if (_navigationPage is null ||
            _persistence is null ||
            _model is null)
        {
            return;
        }

        List<NavigatedPage> pages =
            _persistence.LoadNavigationStack();

        foreach (NavigatedPage? state in pages)
        {
            if (state is null)
                break;

            Page? page = RestorePage(_model, state);

            if (page is null)
                break;

            await _navigationPage.PushAsync(
                page, animated: false);
        }
    }

    private Page? RestorePage(
        StudyDeckModel model,
        NavigatedPage state)
    {
        switch (state.PageName)
        {
            case nameof(DecksPage):
                DeckSortOrder sortOrder =
                    (DeckSortOrder)state.SortOrder;

                return CreateDecksPage(
                    model,
                    state.ShowArchived,
                    Enum.IsDefined(sortOrder)
                        ? sortOrder
                        : DeckSortOrder.NameAscending);

            case nameof(DeckDetailsPage):
                return state.DeckId is Guid deckId
                    ? CreateDeckDetailsPage(model, deckId)
                    : null;

            case nameof(CardEditorPage):
                if (state.DataVersion != model.DataVersion)
                    return null;

                return state.DeckId is Guid editorDeckId
                    ? CreateCardEditorPage(
                        model,
                        editorDeckId,
                        state.CardId,
                        state.Question,
                        state.Answer)
                    : null;

            case nameof(ImportPage):
                if (state.DataVersion != model.DataVersion)
                {
                    if (state.DeckId is null &&
                        _navigationPage?.CurrentPage.BindingContext is DecksViewModel decksViewModel)
                    {
                        decksViewModel.ShowArchived = false;
                    }

                    return null;
                }

                return CreateImportPage(
                    model,
                    state.DeckId,
                    state.JsonContent,
                    state.HasPreview);

            case nameof(PracticePage):
                if (model.ActivePracticeSession is { } activeSession &&
                    activeSession.Id == state.SessionId)
                {
                    return CreatePracticePage(model);
                }

                if (model.PendingResultsSession is { } pendingSession &&
                    pendingSession.Id == state.SessionId &&
                    IsValidResultsSession(pendingSession))
                {
                    return CreateResultsPage(pendingSession);
                }

                return null;

            case nameof(ResultsPage):
                return state.ResultsSession is { } resultsSession &&
                       IsValidResultsSession(resultsSession)
                    ? CreateResultsPage(resultsSession)
                    : null;

            case nameof(SettingsPage):
                return CreateSettingsPage();

            default:
                return null;
        }
    }

    private static bool IsValidResultsSession(
        PracticeSession session)
    {
        if (session.Id == Guid.Empty ||
            !session.IsEnded ||
            !Enum.IsDefined(session.Mode) ||
            session.CardIds is not { Count: > 0 } ||
            session.Reviews is null ||
            session.Reviews.Count > session.CardIds.Count)
        {
            return false;
        }

        if (session.DeckId.HasValue &&
            string.IsNullOrWhiteSpace(session.DeckName))
        {
            return false;
        }

        if (session.DeckId is null &&
            session.Mode != PracticeMode.DueCards)
        {
            return false;
        }

        if (session.CardIds.Contains(Guid.Empty) ||
            session.CardIds.Distinct().Count() != session.CardIds.Count)
        {
            return false;
        }

        for (int i = 0; i < session.Reviews.Count; i++)
        {
            CardReview review = session.Reviews[i];

            if (review is null ||
                review.CardId != session.CardIds[i] ||
                !Enum.IsDefined(review.Rating))
            {
                return false;
            }
        }

        return true;
    }
}
