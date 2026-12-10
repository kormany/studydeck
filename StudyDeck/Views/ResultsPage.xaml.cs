using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class ResultsPage : ContentPage
{
    private readonly INavigationSystem _navigation;

    public ResultsPage(
        ResultsViewModel viewModel,
        INavigationSystem navigation)
    {
        InitializeComponent();

        _navigation = navigation;
        BindingContext = viewModel;
    }

    private async void OnDoneClicked(object? sender, EventArgs e)
    {
        await _navigation.GoBackAsync();
    }
}