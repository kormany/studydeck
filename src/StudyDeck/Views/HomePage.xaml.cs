using StudyDeck.Model.Practice;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;

    public HomePage(HomeViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.Refresh();
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        await _viewModel.OpenSettingsAsync();
    }

    private async void OnContinuePracticeClicked(object? sender, EventArgs e)
    {
        await _viewModel.ContinuePracticeAsync();
    }

    private async void OnPracticeAllDueClicked(object? sender, EventArgs e)
    {
        PracticeOperationResult result =
            await _viewModel.StartAllDuePracticeAsync();

        if (result != PracticeOperationResult.Success)
        {
            await DisplayAlertAsync(
                "Unable to start practice",
                OperationMessages.GetMessage(result),
                "OK");
        }
    }

    private async void OnBrowseDecksClicked(object? sender, EventArgs e)
    {
        await _viewModel.OpenDecksAsync();
    }

    private async void OnDeckTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is Guid deckId)
            await _viewModel.OpenDeckAsync(deckId);
    }
}