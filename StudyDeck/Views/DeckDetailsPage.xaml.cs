using StudyDeck.Model;
using StudyDeck.Model.Entities;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class DeckDetailsPage : ContentPage
{
    private readonly DeckDetailsViewModel _viewModel;
    private readonly Func<Guid, Guid?, Page> _createCardEditorPage;
    private readonly Func<Guid, Page> _createImportPage;
    private bool _isNavigating;
    private bool _isDeleting;


    public DeckDetailsPage(
        DeckDetailsViewModel viewModel,
        Func<Guid, Guid?, Page> createCardEditorPage,
        Func<Guid, Page> createImportPage)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _createCardEditorPage = createCardEditorPage;
        _createImportPage = createImportPage;

        BindingContext = _viewModel;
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
        if (!_isNavigating && !_isDeleting)
            await Navigation.PopAsync();
    }

    private async void OnOptionsClicked(object? sender, EventArgs e)
    {
        if (!_viewModel.Exists || _isNavigating || _isDeleting)
            return;

        string archiveOption = _viewModel.IsArchived
            ? "Restore deck"
            : "Archive deck";

        string? selectedOption = await DisplayActionSheetAsync(
            "Deck options",
            "Cancel",
            null,
            "Rename deck",
            "Import flashcards",
            archiveOption,
            "Delete deck");

        if (selectedOption == "Rename deck")
        {
            await RenameDeckAsync();
        }
        else if (selectedOption == "Import flashcards")
        {
            await OpenImportPageAsync();
        }
        else if (selectedOption == archiveOption)
        {
            DeckOperationResult result =
                _viewModel.SetArchived(!_viewModel.IsArchived);

            await HandleOperationResultAsync(result);
        }
        else if (selectedOption == "Delete deck")
        {
            await DeleteDeckAsync();
        }
    }

    private async Task RenameDeckAsync()
    {
        string? name = await DisplayPromptAsync(
            "Rename deck",
            "Enter a new name for your deck.",
            accept: "Save",
            cancel: "Cancel",
            initialValue: _viewModel.Name);

        if (name is null)
            return;

        DeckOperationResult result = _viewModel.RenameDeck(name);

        await HandleOperationResultAsync(result);
    }

    private async Task DeleteDeckAsync()
    {
        bool confirmed = await DisplayAlertAsync(
            "Delete deck",
            $"Are you sure you want to delete \"{_viewModel.Name}\" and all its flashcards?",
            "Delete",
            "Cancel");

        if (!confirmed)
            return;

        DeckOperationResult result = _viewModel.DeleteDeck();

        if (result == DeckOperationResult.Success)
        {
            await Navigation.PopAsync();
            return;
        }

        await HandleOperationResultAsync(result);
    }

    private async void OnAddCardClicked(object? sender, EventArgs e)
    {
        await OpenCardEditorAsync(null);
    }

    private async void OnDeleteCardClicked(object? sender, EventArgs e)
    {
        if (_isDeleting || _isNavigating || !_viewModel.Exists)
            return;

        if (sender is not Button button ||
            button.CommandParameter is not Guid cardId)
        {
            return;
        }

        _isDeleting = true;

        try
        {
            bool confirmed = await DisplayAlertAsync(
                "Delete flashcard",
                "Are you sure you want to delete this flashcard?",
                "Delete",
                "Cancel");

            if (!confirmed)
                return;

            CardOperationResult result = _viewModel.DeleteCard(cardId);

            switch (result)
            {
                case CardOperationResult.CardNotFound:
                    await DisplayAlertAsync(
                        "Flashcard not found",
                        "This flashcard no longer exists.",
                        "OK");
                    break;

                case CardOperationResult.DeckNotFound:
                    await DisplayAlertAsync(
                        "Deck not found",
                        "This deck no longer exists.",
                        "OK");

                    await Navigation.PopAsync();
                    break;

                case CardOperationResult.PersistenceFailed:
                    await DisplayAlertAsync(
                        "Save failed",
                        "The flashcard could not be deleted.",
                        "OK");
                    break;

                case CardOperationResult.PracticeInProgress:
                    await DisplayAlertAsync(
                        "Practice in progress",
                        "This flashcard is part of an active practice session.",
                        "OK");
                    break;
            }
        }
        finally
        {
            _isDeleting = false;
        }
    }

    private async void OnCardTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not Guid cardId)
            return;

        await OpenCardEditorAsync(cardId);
    }

    private async Task OpenCardEditorAsync(Guid? cardId)
    {
        if (_isNavigating || _isDeleting || !_viewModel.Exists)
            return;

        _isNavigating = true;

        try
        {
            Page page = _createCardEditorPage(
                _viewModel.DeckId, cardId);

            await Navigation.PushAsync(page);
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async Task HandleOperationResultAsync(
        DeckOperationResult result)
    {
        switch (result)
        {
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

            case DeckOperationResult.DeckNotFound:
                await DisplayAlertAsync(
                    "Deck not found",
                    "This deck no longer exists.",
                    "OK");

                await Navigation.PopAsync();
                break;

            case DeckOperationResult.PersistenceFailed:
                await DisplayAlertAsync(
                    "Save failed",
                    "The changes could not be saved.",
                    "OK");
                break;

            case DeckOperationResult.PracticeInProgress:
                await DisplayAlertAsync(
                    "Practice in progress",
                    "End the active practice session before archiving or deleting this deck.",
                    "OK");
                break;
        }
    }

    private async Task OpenImportPageAsync()
    {
        if (_isNavigating || _isDeleting || !_viewModel.Exists)
            return;

        _isNavigating = true;

        try
        {
            Page page = _createImportPage(_viewModel.DeckId);

            await Navigation.PushAsync(page);
        }
        finally
        {
            _isNavigating = false;
        }
    }
}