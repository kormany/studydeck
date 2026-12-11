using System.Diagnostics;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using StudyDeck.Model;
using StudyDeck.Persistence;
using StudyDeck.Persistence.TextJSON;
using StudyDeck.ViewModel;
using StudyDeck.Views;

namespace StudyDeck;

public partial class App : Application, INavigationSystem
{
    private const string ThemePreferenceKey = "app_theme";

    private IStudyDeckPersistence? _persistence;
    private StudyDeckModel? _model;
    private NavigationPage? _navigationPage;

    public App()
    {
        InitializeComponent();

        UserAppTheme = GetAppTheme(LoadTheme());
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
            Debug.WriteLine(exception);

            return new Window(CreateLoadingErrorPage());
        }
    }

    private static ThemeMode LoadTheme()
    {
        ThemeMode theme = (ThemeMode)Preferences.Default.Get(
            ThemePreferenceKey,
            (int)ThemeMode.System);

        return Enum.IsDefined(theme)
            ? theme
            : ThemeMode.System;
    }

    private void OnThemeChanged(object? sender, ThemeMode theme)
    {
        Preferences.Default.Set(ThemePreferenceKey, (int)theme);

        UserAppTheme = GetAppTheme(theme);
    }

    private static AppTheme GetAppTheme(ThemeMode theme)
    {
        return theme switch
        {
            ThemeMode.Light => AppTheme.Light,
            ThemeMode.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }

    private static Page CreateLoadingErrorPage()
    {
        ContentPage page = new()
        {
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
                               "Your existing data has not been overwritten.",
                        FontSize = 16,
                        HorizontalTextAlignment = TextAlignment.Center
                    }
                }
            }
        };

        page.SetAppThemeColor(
            VisualElement.BackgroundColorProperty,
            Color.FromArgb("#F8FAFC"),
            Color.FromArgb("#0F172A"));

        return page;
    }
}