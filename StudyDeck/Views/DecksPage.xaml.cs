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

        SynchronizePickers();

        ArchivePicker.SelectedIndexChanged += OnArchiveChanged;
        SortPicker.SelectedIndexChanged += OnSortChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.Activate();
        SynchronizePickers();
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

    private void OnArchiveChanged(object? sender, EventArgs e)
    {
        if (ArchivePicker.SelectedIndex >= 0)
            _viewModel.ShowArchived =
                ArchivePicker.SelectedIndex == 1;
    }

    private void OnSortChanged(object? sender, EventArgs e)
    {
        DeckSortOrder sortOrder =
            (DeckSortOrder)SortPicker.SelectedIndex;

        if (Enum.IsDefined(sortOrder))
            _viewModel.SortOrder = sortOrder;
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
        {
            SynchronizePickers();
            return;
        }

        await DisplayAlertAsync(
            "Unable to create deck",
            OperationMessages.GetMessage(result),
            "OK");
    }

    private void SynchronizePickers()
    {
        ArchivePicker.SelectedIndex =
            _viewModel.ShowArchived ? 1 : 0;

        SortPicker.SelectedIndex =
            (int)_viewModel.SortOrder;
    }
}