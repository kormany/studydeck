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

        BindingContext = viewModel;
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
        return _isShowingOptions ||
            _isNavigating ||
            base.OnBackButtonPressed();
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        if (_isShowingOptions || _isNavigating)
            return;

        _isShowingOptions = true;

        try
        {
            string? option = await DisplayActionSheetAsync(
                "Practice options",
                "Cancel",
                null,
                "Pause practice",
                "End practice");

            switch (option)
            {
                case "Pause practice":
                    await NavigateAsync(_navigation.GoBackAsync);
                    break;

                case "End practice":
                    await ConfirmEndPracticeAsync();
                    break;
            }
        }
        finally
        {
            _isShowingOptions = false;
        }
    }

    private async void OnPracticeEnded(
        object? sender,
        PracticeSession session)
    {
        await NavigateAsync(
            () => _navigation.ShowResultsAsync(session));
    }

    private async Task ConfirmEndPracticeAsync()
    {
        bool confirmed = await DisplayAlertAsync(
            "End practice",
            "Do you want to end this practice session?",
            "End practice",
            "Cancel");

        if (confirmed)
            _viewModel.EndPractice();
    }

    private async Task NavigateAsync(Func<Task> navigate)
    {
        if (_isNavigating)
            return;

        _isNavigating = true;

        try
        {
            await navigate();
        }
        finally
        {
            _isNavigating = false;
        }
    }
}