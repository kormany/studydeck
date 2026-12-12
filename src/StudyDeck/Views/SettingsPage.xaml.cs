using System.Diagnostics;
using Microsoft.Maui.ApplicationModel;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class SettingsPage : ContentPage
{
    private const string RepositoryUrl =
        "https://github.com/kormany/studydeck";

    private readonly SettingsViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    private bool _isSelectingTheme;
    private bool _isOpeningRepository;

    public SettingsPage(
        SettingsViewModel viewModel,
        INavigationSystem navigation)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _navigation = navigation;

        BindingContext = viewModel;
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await _navigation.GoBackAsync();
    }

    private async void OnThemeClicked(object? sender, EventArgs e)
    {
        if (_isSelectingTheme)
            return;

        _isSelectingTheme = true;

        try
        {
            string? option = await DisplayActionSheetAsync(
                "Theme",
                "Cancel",
                null,
                Enum.GetNames<ThemeMode>());

            if (Enum.TryParse(option, out ThemeMode theme))
                _viewModel.SelectedTheme = theme;
        }
        finally
        {
            _isSelectingTheme = false;
        }
    }

    private async void OnGitHubClicked(object? sender, EventArgs e)
    {
        if (_isOpeningRepository)
            return;

        _isOpeningRepository = true;

        try
        {
            bool opened = await Browser.Default.OpenAsync(
                RepositoryUrl,
                BrowserLaunchMode.External);

            if (!opened)
                await ShowRepositoryErrorAsync();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            await ShowRepositoryErrorAsync();
        }
        finally
        {
            _isOpeningRepository = false;
        }
    }

    private Task ShowRepositoryErrorAsync()
    {
        return DisplayAlertAsync(
            "Unable to open link",
            "The GitHub repository could not be opened.",
            "OK");
    }
}