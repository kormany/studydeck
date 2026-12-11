using Microsoft.Maui.ApplicationModel;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class SettingsPage : ContentPage
{
    private readonly INavigationSystem _navigation;

    public SettingsPage(
        SettingsViewModel viewModel,
        INavigationSystem navigation)
    {
        InitializeComponent();

        _navigation = navigation;
        BindingContext = viewModel;
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await _navigation.GoBackAsync();
    }

    private async void OnGitHubTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            bool opened = await Browser.Default.OpenAsync(
                "https://github.com/kormany/studydeck",
                BrowserLaunchMode.External);

            if (!opened)
            {
                await DisplayAlertAsync(
                    "Unable to open link",
                    "The GitHub repository could not be opened.",
                    "OK");
            }
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);

            await DisplayAlertAsync(
                "Unable to open link",
                "The GitHub repository could not be opened.",
                "OK");
        }
    }
}