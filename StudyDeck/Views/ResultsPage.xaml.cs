using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class ResultsPage : ContentPage
{
    private bool _isNavigating;

    public ResultsPage(ResultsViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = viewModel;
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isNavigating)
            return true;

        return base.OnBackButtonPressed();
    }

    private async void OnDoneClicked(
        object? sender, EventArgs e)
    {
        if (_isNavigating)
            return;

        _isNavigating = true;

        try
        {
            await Navigation.PopAsync();
        }
        finally
        {
            _isNavigating = false;
        }
    }
}