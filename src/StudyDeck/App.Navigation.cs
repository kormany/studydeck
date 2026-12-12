using Microsoft.Maui.ApplicationModel;
using StudyDeck.Model;
using StudyDeck.Persistence.Entities;
using StudyDeck.Persistence.TextJSON;
using StudyDeck.ViewModel;
using StudyDeck.Views;

namespace StudyDeck;

public partial class App
{
    private readonly SemaphoreSlim _navigationGate = new(1, 1);
    private bool _isNavigating;

    public Task OpenDecksAsync()
    {
        return OpenPageAsync(model => CreateDecksPage(model));
    }

    public Task OpenDeckDetailsAsync(Guid deckId)
    {
        return OpenPageAsync(model =>
            CreateDeckDetailsPage(model, deckId));
    }

    public Task OpenCardEditorAsync(
        Guid deckId,
        Guid? cardId = null)
    {
        return OpenPageAsync(model =>
            CreateCardEditorPage(model, deckId, cardId));
    }

    public Task OpenImportAsync(Guid? deckId = null)
    {
        return OpenPageAsync(model =>
            CreateImportPage(model, deckId));
    }

    public Task CompleteImportAsync()
    {
        return NavigateAsync(async navigation =>
        {
            if (navigation.CurrentPage.BindingContext
                is not ImportViewModel viewModel)
            {
                return;
            }

            IReadOnlyList<Page> stack =
                navigation.Navigation.NavigationStack;

            if (stack.Count <= 1)
                return;

            if (viewModel.DeckId is null &&
                stack[^2].BindingContext is DecksViewModel decksViewModel)
            {
                decksViewModel.ShowArchived = false;
            }

            await navigation.PopAsync();
        }, waitForTurn: true);
    }

    public Task OpenPracticeAsync()
    {
        return OpenPageAsync(CreatePracticePage);
    }

    public Task ShowResultsAsync(PracticeSession session)
    {
        return NavigateAsync(async navigation =>
        {
            if (navigation.CurrentPage is not PracticePage practicePage)
                return;

            ResultsPage resultsPage = CreateResultsPage(session);

            navigation.Navigation.InsertPageBefore(
                resultsPage,
                practicePage);

            await navigation.PopAsync();
        }, waitForTurn: true);
    }

    public Task OpenSettingsAsync()
    {
        return OpenPageAsync(_ => CreateSettingsPage());
    }

    public Task GoBackAsync()
    {
        return NavigateAsync(async navigation =>
        {
            if (navigation.Navigation.NavigationStack.Count > 1)
                await navigation.PopAsync();
        }, waitForTurn: true);
    }

    private Task OpenPageAsync(
        Func<StudyDeckModel, Page?> createPage)
    {
        if (_model is not StudyDeckModel model)
            return Task.CompletedTask;

        return NavigateAsync(async navigation =>
        {
            Page? page = createPage(model);

            if (page is not null)
                await navigation.PushAsync(page);
        });
    }

    private async Task NavigateAsync(
        Func<NavigationPage, Task> navigate,
        bool waitForTurn = false)
    {
        if (_navigationPage is not NavigationPage navigation || _isRestoring)
            return;

        Page sourcePage = navigation.CurrentPage;

        if (waitForTurn)
            await _navigationGate.WaitAsync();
        else if (!await _navigationGate.WaitAsync(0))
            return;

        try
        {
            if (_isRestoring ||
                !ReferenceEquals(navigation, _navigationPage) ||
                !ReferenceEquals(sourcePage, navigation.CurrentPage))
            {
                return;
            }

            _isNavigating = true;

            try
            {
                await navigate(navigation);
            }
            finally
            {
                _isNavigating = false;

                SaveNavigationState();
                RefreshVisiblePage();
            }
        }
        finally
        {
            _navigationGate.Release();
        }
    }

    private DecksPage CreateDecksPage(
        StudyDeckModel model,
        bool showArchived = false,
        DeckSortOrder sortOrder = DeckSortOrder.NameAscending)
    {
        DecksViewModel viewModel = new(model)
        {
            ShowArchived = showArchived,
            SortOrder = sortOrder
        };

        return new DecksPage(viewModel, this);
    }

    private DeckDetailsPage? CreateDeckDetailsPage(
        StudyDeckModel model,
        Guid deckId)
    {
        DeckDetailsViewModel viewModel = new(model, deckId);

        return viewModel.Exists
            ? new DeckDetailsPage(viewModel, this)
            : null;
    }

    private CardEditorPage? CreateCardEditorPage(
        StudyDeckModel model,
        Guid deckId,
        Guid? cardId = null,
        string? question = null,
        string? answer = null)
    {
        CardEditorViewModel viewModel = new(model, deckId, cardId);

        if (!viewModel.Exists)
            return null;

        if (cardId.HasValue &&
            model.IsCardInActivePractice(deckId, cardId.Value))
        {
            return null;
        }

        viewModel.Question = question ?? viewModel.Question;
        viewModel.Answer = answer ?? viewModel.Answer;

        return new CardEditorPage(viewModel, this);
    }

    private ImportPage? CreateImportPage(
        StudyDeckModel model,
        Guid? deckId = null,
        string? jsonContent = null,
        bool hasPreview = false)
    {
        if (deckId.HasValue &&
            model.FindDeck(deckId.Value) is null)
        {
            return null;
        }

        ImportViewModel viewModel = new(
            model,
            new JsonDeckImportReader(),
            deckId)
        {
            JsonContent = jsonContent ?? string.Empty
        };

        if (hasPreview && viewModel.PreviewCommand.CanExecute(null))
            viewModel.PreviewCommand.Execute(null);

        return new ImportPage(viewModel, this);
    }

    private PracticePage? CreatePracticePage(StudyDeckModel model)
    {
        return model.HasActivePractice
            ? new PracticePage(new PracticeViewModel(model), this)
            : null;
    }

    private ResultsPage CreateResultsPage(PracticeSession session)
    {
        return new ResultsPage(new ResultsViewModel(session), this);
    }

    private SettingsPage CreateSettingsPage()
    {
        SettingsViewModel viewModel = new(
            LoadTheme(),
            AppInfo.Current.VersionString);

        viewModel.ThemeChanged += OnThemeChanged;

        return new SettingsPage(viewModel, this);
    }
}
