using StudyDeck.Model;
using StudyDeck.Persistence.Entities;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class DecksPage : ContentPage
{
    private readonly DecksViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    public DecksPage(
    DecksViewModel viewModel,
    INavigationSystem navigation)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _navigation = navigation;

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
    object? sender,
    SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Deck deck)
            return;

        if (sender is CollectionView collectionView)
            collectionView.SelectedItem = null;

        await _navigation.OpenDeckDetailsAsync(deck.Id);
    }

    private async void OnImportClicked(object? sender, EventArgs e)
    {
        await _navigation.OpenImportAsync();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await _navigation.GoBackAsync();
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
}