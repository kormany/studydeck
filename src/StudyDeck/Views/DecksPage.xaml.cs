using StudyDeck.Model;
using StudyDeck.Persistence.Entities;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class DecksPage : ContentPage
{
    private readonly DecksViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    private bool _isBusy;

    public DecksPage(
        DecksViewModel viewModel,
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

        _viewModel.Activate();
    }

    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();

        base.OnDisappearing();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (!_isBusy)
            await _navigation.GoBackAsync();
    }

    private async void OnAddDeckClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;

        try
        {
            string? option = await DisplayActionSheetAsync(
                "Add deck",
                "Cancel",
                null,
                "Create manually",
                "Import JSON");

            switch (option)
            {
                case "Create manually":
                    await CreateDeckAsync();
                    break;

                case "Import JSON":
                    await _navigation.OpenImportAsync();
                    break;
            }
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnArchiveClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;

        try
        {
            string? option = await DisplayActionSheetAsync(
                "Filter decks",
                "Cancel",
                null,
                "Active",
                "Archived");

            if (option is "Active" or "Archived")
                _viewModel.ShowArchived = option == "Archived";
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnSortClicked(object? sender, EventArgs e)
    {
        if (_isBusy)
            return;

        _isBusy = true;

        try
        {
            string? option = await DisplayActionSheetAsync(
                "Sort by",
                "Cancel",
                null,
                "Name (A–Z)",
                "Name (Z–A)",
                "Recently updated");

            _viewModel.SortOrder = option switch
            {
                "Name (A–Z)" => DeckSortOrder.NameAscending,
                "Name (Z–A)" => DeckSortOrder.NameDescending,
                "Recently updated" => DeckSortOrder.RecentlyUpdated,
                _ => _viewModel.SortOrder
            };
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async void OnDeckSelected(
        object? sender,
        SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Deck deck)
            return;

        if (sender is CollectionView collectionView)
            collectionView.SelectedItem = null;

        if (_isBusy)
            return;

        _isBusy = true;

        try
        {
            await _navigation.OpenDeckDetailsAsync(deck.Id);
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async Task CreateDeckAsync()
    {
        string? name = await DisplayPromptAsync(
            "Create deck",
            "Enter a name for your deck.",
            accept: "Create",
            cancel: "Cancel",
            placeholder: "Deck name");

        if (name is null)
            return;

        DeckOperationResult result = _viewModel.AddDeck(name);

        if (result == DeckOperationResult.Success)
            return;

        await DisplayAlertAsync(
            "Unable to create deck",
            OperationMessages.GetMessage(result),
            "OK");
    }
}
