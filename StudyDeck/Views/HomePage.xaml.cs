using StudyDeck.ViewModel;
using StudyDeck.Model.Practice;

namespace StudyDeck.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;

    public HomePage(HomeViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
    }

    private async void OnBrowseDecksClicked(object? sender, EventArgs e)
    {
        await _viewModel.OpenDecksAsync();
    }

    private async void OnContinuePracticeClicked(object? sender, EventArgs e)
    {
        await _viewModel.ContinuePracticeAsync();
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        await _viewModel.OpenSettingsAsync();
    }

    private async void OnDeckTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is Guid deckId)
            await _viewModel.OpenDeckAsync(deckId);
    }

    private async void OnPracticeAllDueClicked(
    object? sender,
    EventArgs e)
    {
        PracticeOperationResult result =
            await _viewModel.StartAllDuePracticeAsync();

        if (result == PracticeOperationResult.Success)
            return;

        string message = result switch
        {
            PracticeOperationResult.NoCardsAvailable =>
                "No flashcards are due for review.",

            PracticeOperationResult.SessionAlreadyActive =>
                "Another practice session is already active.",

            PracticeOperationResult.PersistenceFailed =>
                "The practice session could not be saved.",

            _ => "The practice session could not be started."
        };

        await DisplayAlertAsync(
            "Unable to start practice",
            message,
            "OK");
    }
}