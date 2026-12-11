using StudyDeck.Model;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class CardEditorPage : ContentPage
{
    private readonly CardEditorViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    private bool _isHandlingResult;

    public CardEditorPage(
        CardEditorViewModel viewModel,
        INavigationSystem navigation)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _navigation = navigation;

        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.SaveCompleted += OnSaveCompleted;
    }

    protected override void OnDisappearing()
    {
        _viewModel.SaveCompleted -= OnSaveCompleted;

        base.OnDisappearing();
    }

    protected override bool OnBackButtonPressed()
    {
        return _isHandlingResult || base.OnBackButtonPressed();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (!_isHandlingResult)
            await _navigation.GoBackAsync();
    }

    private async void OnSaveCompleted(
        object? sender,
        CardOperationResult result)
    {
        if (_isHandlingResult)
            return;

        _isHandlingResult = true;

        try
        {
            if (result == CardOperationResult.Success)
            {
                await _navigation.GoBackAsync();

                return;
            }

            await DisplayAlertAsync(
                "Unable to save flashcard",
                OperationMessages.GetMessage(result),
                "OK");

            if (result is CardOperationResult.DeckNotFound or
                CardOperationResult.CardNotFound)
            {
                await _navigation.GoBackAsync();
            }
        }
        finally
        {
            _isHandlingResult = false;
        }
    }
}