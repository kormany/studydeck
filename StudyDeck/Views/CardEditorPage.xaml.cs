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

        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.SaveCompleted += OnSaveCompleted;

        if (!_viewModel.Exists)
        {
            await DisplayAlertAsync(
                "Not found",
                "The deck or flashcard no longer exists.",
                "OK");

            await _navigation.GoBackAsync();
        }
    }

    protected override void OnDisappearing()
    {
        _viewModel.SaveCompleted -= OnSaveCompleted;

        base.OnDisappearing();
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
            switch (result)
            {
                case CardOperationResult.Success:
                    await _navigation.GoBackAsync();
                    break;

                case CardOperationResult.EmptyQuestion:
                    await DisplayAlertAsync(
                        "Invalid question",
                        "The question cannot be empty.",
                        "OK");
                    break;

                case CardOperationResult.EmptyAnswer:
                    await DisplayAlertAsync(
                        "Invalid answer",
                        "The answer cannot be empty.",
                        "OK");
                    break;

                case CardOperationResult.DuplicateCard:
                    await DisplayAlertAsync(
                        "Duplicate flashcard",
                        "An identical flashcard already exists in this deck.",
                        "OK");
                    break;

                case CardOperationResult.DeckNotFound:
                case CardOperationResult.CardNotFound:
                    await DisplayAlertAsync(
                        "Not found",
                        "The deck or flashcard no longer exists.",
                        "OK");

                    await _navigation.GoBackAsync();
                    break;

                case CardOperationResult.PersistenceFailed:
                    await DisplayAlertAsync(
                        "Save failed",
                        "The flashcard could not be saved.",
                        "OK");
                    break;

                case CardOperationResult.PracticeInProgress:
                    await DisplayAlertAsync(
                        "Practice in progress",
                        "End the active practice session before editing this flashcard.",
                        "OK");
                    break;
            }
        }
        finally
        {
            _isHandlingResult = false;
        }
    }
}