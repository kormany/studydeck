using StudyDeck.ViewModel;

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
}