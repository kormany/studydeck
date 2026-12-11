using System.Diagnostics;
using StudyDeck.Persistence;
using StudyDeck.Persistence.Entities;
using StudyDeck.ViewModel;
using StudyDeck.Views;

namespace StudyDeck;

public partial class App
{
    private bool _isRestoring;

    private void RegisterLifecycleEvents(Window window)
    {
        _isRestoring = true;

        window.Created += OnWindowCreated;
        window.Deactivated += OnWindowDeactivated;
        window.Stopped += OnWindowStopped;
        window.Destroying += OnWindowDestroying;

        if (_navigationPage is not null)
        {
            _navigationPage.Popped += OnNavigationChanged;
            _navigationPage.PoppedToRoot += OnNavigationChanged;
        }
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
        }
    }

    private void OnWindowDeactivated(
        object? sender,
        EventArgs e)
    {
        SaveNavigationState();
    }

    private void OnWindowStopped(
        object? sender,
        EventArgs e)
    {
        SaveNavigationState();
    }

    private void OnWindowDestroying(
        object? sender,
        EventArgs e)
    {
        SaveNavigationState();

        if (sender is Window window)
        {
            window.Created -= OnWindowCreated;
            window.Deactivated -= OnWindowDeactivated;
            window.Stopped -= OnWindowStopped;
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

        List<NavigatedPage> pages = new();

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
                SearchText = viewModel.SearchText,
                ShowArchived = viewModel.ShowArchived,
                SortDescending =
                    viewModel.SortOrder == DeckSortOrder.NameDescending
            },

            DeckDetailsViewModel viewModel => new NavigatedPage
            {
                PageName = nameof(DeckDetailsPage),
                DeckId = viewModel.DeckId,
                SearchText = viewModel.SearchText
            },

            CardEditorViewModel viewModel => new NavigatedPage
            {
                PageName = nameof(CardEditorPage),
                DeckId = viewModel.DeckId,
                CardId = viewModel.CardId,
                Question = viewModel.Question,
                Answer = viewModel.Answer
            },

            ImportViewModel viewModel => new NavigatedPage
            {
                PageName = nameof(ImportPage),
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

        foreach (NavigatedPage state in pages)
        {
            if (state is null)
                break;

            Page? page = RestorePage(state);

            if (page is null)
                break;

            await _navigationPage.PushAsync(
                page,
                animated: false);
        }
    }

    private Page? RestorePage(NavigatedPage state)
    {
        if (_model is null)
            return null;

        switch (state.PageName)
        {
            case nameof(DecksPage):
                {
                    DecksViewModel viewModel = new(_model)
                    {
                        SearchText = state.SearchText ?? string.Empty,
                        ShowArchived = state.ShowArchived,
                        SortOrder = state.SortDescending
                            ? DeckSortOrder.NameDescending
                            : DeckSortOrder.NameAscending
                    };

                    return new DecksPage(viewModel, this);
                }

            case nameof(DeckDetailsPage):
                {
                    if (state.DeckId is not Guid deckId ||
                        _model.FindDeck(deckId) is null)
                    {
                        return null;
                    }

                    DeckDetailsViewModel viewModel = new(
                        _model,
                        deckId)
                    {
                        SearchText = state.SearchText ?? string.Empty
                    };

                    return new DeckDetailsPage(viewModel, this);
                }

            case nameof(CardEditorPage):
                {
                    if (state.DeckId is not Guid deckId)
                        return null;

                    CardEditorViewModel viewModel = new(
                        _model,
                        deckId,
                        state.CardId);

                    if (!viewModel.Exists)
                        return null;

                    viewModel.Question =
                        state.Question ?? viewModel.Question;

                    viewModel.Answer =
                        state.Answer ?? viewModel.Answer;

                    return new CardEditorPage(viewModel, this);
                }

            case nameof(ImportPage):
                {
                    if (state.DeckId.HasValue &&
                        _model.FindDeck(state.DeckId.Value) is null)
                    {
                        return null;
                    }

                    ImportViewModel viewModel = new(
                        _model,
                        new Persistence.TextJSON.JsonDeckImportReader(),
                        state.DeckId)
                    {
                        JsonContent = state.JsonContent ?? string.Empty
                    };

                    if (state.HasPreview &&
                        viewModel.PreviewCommand.CanExecute(null))
                    {
                        viewModel.PreviewCommand.Execute(null);
                    }

                    return new ImportPage(viewModel, this);
                }

            case nameof(PracticePage):
                {
                    PracticeSession? session =
                        _model.ActivePracticeSession;

                    if (session is null ||
                        session.Id != state.SessionId)
                    {
                        return null;
                    }

                    return new PracticePage(
                        new PracticeViewModel(_model),
                        this);
                }

            case nameof(ResultsPage):
                {
                    PracticeSession? session = state.ResultsSession;

                    if (session is null ||
                        session.EndedAt is null ||
                        session.CardIds is not { Count: > 0 } ||
                        session.Reviews is null ||
                        session.Reviews.Count > session.CardIds.Count ||
                        session.Reviews.Any(review =>
                            review is null ||
                            !Enum.IsDefined(review.Rating)))
                    {
                        return null;
                    }

                    return new ResultsPage(
                        new ResultsViewModel(session),
                        this);
                }

            case nameof(SettingsPage):
                {
                    return CreateSettingsPage();
                }

            default:
                return null;
        }
    }
}