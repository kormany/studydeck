using StudyDeck.Model;
using StudyDeck.Persistence.Entities;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class DecksPage : ContentPage
{
    private readonly DecksViewModel _viewModel;
    private readonly Func<Guid, Page> _createDeckDetailsPage;
    private readonly Func<Page> _createImportPage;
    private bool _isNavigating;

    public DecksPage(
    DecksViewModel viewModel,
    Func<Guid, Page> createDeckDetailsPage,
    Func<Page> createImportPage)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _createDeckDetailsPage = createDeckDetailsPage;
        _createImportPage = createImportPage;

        BindingContext = _viewModel;

        ArchivePicker.SelectedIndex =
            _viewModel.ShowArchived ? 1 : 0;

        SortPicker.SelectedIndex =
            _viewModel.SortOrder == DeckSortOrder.NameDescending ? 1 : 0;

        ArchivePicker.SelectedIndexChanged += OnArchiveChanged;
        SortPicker.SelectedIndexChanged += OnSortChanged;
    }

    private void OnArchiveChanged(object? sender, EventArgs e)
    {
        _viewModel.ShowArchived = ArchivePicker.SelectedIndex == 1;
    }

    private void OnSortChanged(object? sender, EventArgs e)
    {
        _viewModel.SortOrder = SortPicker.SelectedIndex == 1
            ? DeckSortOrder.NameDescending
            : DeckSortOrder.NameAscending;
    }

    private async void OnAddDeckClicked(object? sender, EventArgs e)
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

        switch (result)
        {
            case DeckOperationResult.Success:
                ArchivePicker.SelectedIndex = 0;
                _viewModel.SearchText = string.Empty;
                break;

            case DeckOperationResult.EmptyName:
                await DisplayAlertAsync(
                    "Invalid name",
                    "The deck name cannot be empty.",
                    "OK");
                break;

            case DeckOperationResult.DuplicateName:
                await DisplayAlertAsync(
                    "Duplicate name",
                    "A deck with this name already exists.",
                    "OK");
                break;

            case DeckOperationResult.PersistenceFailed:
                await DisplayAlertAsync(
                    "Save failed",
                    "The deck could not be saved.",
                    "OK");
                break;
        }
    }

    private async void OnDeckSelected(
        object? sender, SelectionChangedEventArgs e)
    {
        if (_isNavigating ||
            e.CurrentSelection.FirstOrDefault() is not Deck deck)
        {
            return;
        }

        _isNavigating = true;

        try
        {
            if (sender is CollectionView collectionView)
                collectionView.SelectedItem = null;

            Page page = _createDeckDetailsPage(deck.Id);

            await Navigation.PushAsync(page);
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async void OnImportClicked(object? sender, EventArgs e)
    {
        if (_isNavigating)
            return;

        _isNavigating = true;

        try
        {
            Page page = _createImportPage();

            await Navigation.PushAsync(page);
        }
        finally
        {
            _isNavigating = false;
        }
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
        if (!_isNavigating)
            await Navigation.PopAsync();
    }
}