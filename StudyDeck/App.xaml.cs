using StudyDeck.Model;
using StudyDeck.Persistence;
using StudyDeck.Persistence.Entities;
using StudyDeck.Persistence.TextJSON;
using StudyDeck.ViewModel;
using StudyDeck.Views;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace StudyDeck;

public partial class App : Application, INavigationSystem
{
    private StudyDeckModel? _model;
    private NavigationPage? _navigationPage;
    private bool _isNavigating;
    private IStudyDeckPersistence? _persistence;

    private const string ThemePreferenceKey = "app_theme";
    public App()
    {
        InitializeComponent();

        UserAppTheme = GetAppTheme(
            Preferences.Default.Get(ThemePreferenceKey, 0));
    }

    public Task OpenSettingsAsync()
    {
        return OpenPageAsync(_ => CreateSettingsPage());
    }

    private Page CreateSettingsPage()
    {
        SettingsViewModel viewModel = new(
            Preferences.Default.Get(ThemePreferenceKey, 0),
            AppInfo.Current.VersionString);

        viewModel.ThemeChanged += OnThemeChanged;

        return new SettingsPage(viewModel, this);
    }

    private void OnThemeChanged(object? sender, int themeIndex)
    {
        Preferences.Default.Set(ThemePreferenceKey, themeIndex);

        UserAppTheme = GetAppTheme(themeIndex);
    }

    private static AppTheme GetAppTheme(int themeIndex)
    {
        return themeIndex switch
        {
            1 => AppTheme.Light,
            2 => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }

    protected override Window CreateWindow(
    IActivationState? activationState)
    {
        try
        {
            string filePath = Path.Combine(
                FileSystem.AppDataDirectory,
                "studydeck.json");

            _persistence = new JsonStudyDeckPersistence(filePath);

            _model = new StudyDeckModel(_persistence);

            HomeViewModel viewModel = new(_model, this);

            _navigationPage = new NavigationPage(
                new HomePage(viewModel));

            Window window = new(_navigationPage);

            RegisterLifecycleEvents(window);

            return window;
        }
        catch (Exception exception) when (
            exception is IOException or
            UnauthorizedAccessException or
            InvalidDataException)
        {
            return new Window(CreateLoadingErrorPage());
        }
    }

    public Task OpenDecksAsync()
    {
        return OpenPageAsync(model =>
            new DecksPage(
                new DecksViewModel(model),
                this));
    }

    public Task OpenDeckDetailsAsync(Guid deckId)
    {
        return OpenPageAsync(model =>
            new DeckDetailsPage(
                new DeckDetailsViewModel(model, deckId),
                this));
    }

    public Task OpenCardEditorAsync(
        Guid deckId,
        Guid? cardId = null)
    {
        return OpenPageAsync(model =>
            new CardEditorPage(
                new CardEditorViewModel(model, deckId, cardId),
                this));
    }

    public Task OpenImportAsync(Guid? deckId = null)
    {
        return OpenPageAsync(model =>
            new ImportPage(
                new ImportViewModel(
                    model,
                    new JsonDeckImportReader(),
                    deckId),
                this));
    }

    public Task OpenPracticeAsync()
    {
        if (_model?.HasActivePractice != true)
            return Task.CompletedTask;

        return OpenPageAsync(model =>
            new PracticePage(
                new PracticeViewModel(model),
                this));
    }

    public Task ShowResultsAsync(PracticeSession session)
    {
        return NavigateAsync(async navigation =>
        {
            if (navigation.CurrentPage is not PracticePage practicePage)
                return;

            ResultsPage resultsPage = new(
                new ResultsViewModel(session),
                this);

            navigation.Navigation.InsertPageBefore(
                resultsPage,
                practicePage);

            await navigation.PopAsync();
        });
    }

    public Task GoBackAsync()
    {
        return NavigateAsync(async navigation =>
        {
            if (navigation.Navigation.NavigationStack.Count > 1)
                await navigation.PopAsync();
        });
    }

    private Task OpenPageAsync(
        Func<StudyDeckModel, Page> createPage)
    {
        if (_model is null)
            return Task.CompletedTask;

        StudyDeckModel model = _model;

        return NavigateAsync(navigation =>
            navigation.PushAsync(createPage(model)));
    }

    private async Task NavigateAsync(
    Func<NavigationPage, Task> navigate)
    {
        if (_navigationPage is null ||
            _isNavigating ||
            _isRestoring)
        {
            return;
        }

        _isNavigating = true;

        try
        {
            await navigate(_navigationPage);
        }
        finally
        {
            _isNavigating = false;
            SaveNavigationState();
        }
    }

    private Page CreateLoadingErrorPage()
    {
        return new ContentPage
        {
            BackgroundColor = UserAppTheme == AppTheme.Dark
                ? Color.FromArgb("#0F172A")
                : Color.FromArgb("#F8FAFC"),

            Content = new VerticalStackLayout
            {
                Padding = 24,
                Spacing = 16,
                VerticalOptions = LayoutOptions.Center,

                Children =
                {
                    new Label
                    {
                        Text = "Unable to load StudyDeck",
                        FontSize = 24,
                        FontAttributes = FontAttributes.Bold,
                        HorizontalTextAlignment = TextAlignment.Center
                    },

                    new Label
                    {
                        Text = "The application data could not be loaded. " +
                               "Your existing data has not been overwritten. " +
                               "Please restart the application.",
                        FontSize = 16,
                        HorizontalTextAlignment = TextAlignment.Center
                    }
                }
            }
        };
    }
}