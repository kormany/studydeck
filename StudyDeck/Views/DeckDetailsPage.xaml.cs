using StudyDeck.Model;
using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;
using StudyDeck.ViewModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using StudyDeck.Persistence.Import;
using StudyDeck.Persistence.TextJSON;

namespace StudyDeck.Views;

public partial class DeckDetailsPage : ContentPage
{
    private readonly DeckDetailsViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    private bool _isNavigating;
    private bool _isDeleting;

    public DeckDetailsPage(
    DeckDetailsViewModel viewModel,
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
            await _navigation.GoBackAsync();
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
            "Share deck",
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
        else if (selectedOption == "Share deck")
        {
            await ShareDeckAsync();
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

        DeckOperationResult result =
            _viewModel.RenameDeck(name);

        await HandleOperationResultAsync(result);
    }

    private async Task ShareDeckAsync()
    {
        if (_isNavigating || _isDeleting)
            return;

        DeckImportData? data = _viewModel.GetExportData();

        if (data?.Cards is not { Count: > 0 })
        {
            await DisplayAlertAsync(
                "Cannot share deck",
                "The deck must contain at least one flashcard.",
                "OK");

            return;
        }

        _isNavigating = true;

        try
        {
            string json = JsonDeckExportWriter.Write(data);

            string directory = Path.Combine(
                FileSystem.CacheDirectory,
                "shared-decks");

            Directory.CreateDirectory(directory);

            string filePath = Path.Combine(
                directory,
                $"studydeck-{Guid.NewGuid():N}.json");

            await File.WriteAllTextAsync(filePath, json);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Share deck",
                File = new ShareFile(filePath, "application/json")
            });
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);

            await DisplayAlertAsync(
                "Share failed",
                "The deck could not be shared.",
                "OK");
        }
        finally
        {
            _isNavigating = false;
        }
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
            await _navigation.GoBackAsync();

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

            CardOperationResult result =
                _viewModel.DeleteCard(cardId);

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

                    await _navigation.GoBackAsync();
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

    private async void OnStartDuePracticeClicked(
        object? sender, EventArgs e)
    {
        await OpenPracticeAsync(PracticeMode.DueCards);
    }

    private async void OnStartAllPracticeClicked(
        object? sender, EventArgs e)
    {
        await OpenPracticeAsync(PracticeMode.AllCards);
    }

    private async void OnContinuePracticeClicked(
        object? sender, EventArgs e)
    {
        await OpenPracticeAsync();
    }

    private async Task OpenCardEditorAsync(Guid? cardId)
    {
        if (_isNavigating || _isDeleting || !_viewModel.Exists)
            return;

        _isNavigating = true;

        try
        {
            await _navigation.OpenCardEditorAsync(
                _viewModel.DeckId,
                cardId);
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async Task OpenImportPageAsync()
    {
        if (_isNavigating || _isDeleting || !_viewModel.Exists)
            return;

        _isNavigating = true;

        try
        {
            await _navigation.OpenImportAsync(_viewModel.DeckId);
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async Task OpenPracticeAsync(PracticeMode? mode = null)
    {
        if (_isNavigating || _isDeleting || !_viewModel.Exists)
            return;

        _isNavigating = true;

        try
        {
            if (mode.HasValue)
            {
                PracticeOperationResult result =
                    _viewModel.StartPractice(mode.Value);

                if (result != PracticeOperationResult.Success)
                {
                    await HandlePracticeResultAsync(result);
                    return;
                }
            }
            else if (!_viewModel.CanContinuePractice)
            {
                return;
            }

            await _navigation.OpenPracticeAsync();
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

                await _navigation.GoBackAsync();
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

    private async Task HandlePracticeResultAsync(
        PracticeOperationResult result)
    {
        string message = result switch
        {
            PracticeOperationResult.DeckNotFound =>
                "The selected deck no longer exists.",

            PracticeOperationResult.DeckArchived =>
                "Archived decks cannot be practiced.",

            PracticeOperationResult.NoCardsAvailable =>
                "There are no flashcards available for practice.",

            PracticeOperationResult.SessionAlreadyActive =>
                "Another practice session is already active.",

            PracticeOperationResult.PersistenceFailed =>
                "The practice session could not be saved.",

            _ => "The practice session could not be started."
        };

        await DisplayAlertAsync(
            "Practice unavailable",
            message,
            "OK");
    }
}