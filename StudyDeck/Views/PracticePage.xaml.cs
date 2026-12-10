using StudyDeck.Persistence.Entities;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class PracticePage : ContentPage
{
    private readonly PracticeViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    private bool _isShowingOptions;
    private bool _isNavigating;

    public PracticePage(
        PracticeViewModel viewModel,
        INavigationSystem navigation)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _navigation = navigation;

        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.PracticeEnded += OnPracticeEnded;
        _viewModel.Activate();
    }

    protected override void OnDisappearing()
    {
        _viewModel.PracticeEnded -= OnPracticeEnded;
        _viewModel.Deactivate();

        base.OnDisappearing();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isShowingOptions || _isNavigating)
            return true;

        return base.OnBackButtonPressed();
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        if (_isShowingOptions || _isNavigating)
            return;

        _isShowingOptions = true;

        try
        {
            string? selectedOption =
                await DisplayActionSheetAsync(
                    "Practice options",
                    "Cancel",
                    null,
                    "Pause practice",
                    "End practice");

            if (selectedOption == "Pause practice")
            {
                await PausePracticeAsync();
            }
            else if (selectedOption == "End practice")
            {
                bool confirmed = await DisplayAlertAsync(
                    "End practice",
                    "Do you want to end this practice session?",
                    "End practice",
                    "Cancel");

                if (confirmed)
                    _viewModel.EndPractice();
            }
        }
        finally
        {
            _isShowingOptions = false;
        }
    }

    private async Task PausePracticeAsync()
    {
        if (_isNavigating)
            return;

        _isNavigating = true;

        try
        {
            await _navigation.GoBackAsync();
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async void OnPracticeEnded(
        object? sender,
        PracticeSession session)
    {
        if (_isNavigating)
            return;

        _isNavigating = true;

        try
        {
            await _navigation.ShowResultsAsync(session);
        }
        finally
        {
            _isNavigating = false;
        }
    }
}