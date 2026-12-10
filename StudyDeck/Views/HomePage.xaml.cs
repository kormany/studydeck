using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;
    private readonly Func<Page> _createDecksPage;
    private readonly Func<Guid, Page> _createDeckDetailsPage;
    private readonly Func<Page> _createPracticePage;

    private bool _isNavigating;

    public HomePage(
        HomeViewModel viewModel,
        Func<Page> createDecksPage,
        Func<Guid, Page> createDeckDetailsPage,
        Func<Page> createPracticePage)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _createDecksPage = createDecksPage;
        _createDeckDetailsPage = createDeckDetailsPage;
        _createPracticePage = createPracticePage;

        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
    }

    private async void OnBrowseDecksClicked(object? sender, EventArgs e)
    {
        await NavigateAsync(_createDecksPage);
    }

    private async void OnContinuePracticeClicked(object? sender, EventArgs e)
    {
        if (_viewModel.HasActivePractice)
            await NavigateAsync(_createPracticePage);
    }

    private async void OnDeckTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is Guid deckId)
            await NavigateAsync(() => _createDeckDetailsPage(deckId));
    }

    private async Task NavigateAsync(Func<Page> createPage)
    {
        if (_isNavigating)
            return;

        _isNavigating = true;

        try
        {
            await Navigation.PushAsync(createPage());
        }
        finally
        {
            _isNavigating = false;
        }
    }
}