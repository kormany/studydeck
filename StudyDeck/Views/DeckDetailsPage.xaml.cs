using System.Diagnostics;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using StudyDeck.Model;
using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;
using StudyDeck.Persistence.Import;
using StudyDeck.Persistence.TextJSON;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class DeckDetailsPage : ContentPage
{
    private readonly DeckDetailsViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    private bool _isBusy;

    public DeckDetailsPage(
        DeckDetailsViewModel viewModel,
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

    protected override bool OnBackButtonPressed()
    {
        return _isBusy || base.OnBackButtonPressed();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await RunActionAsync(_navigation.GoBackAsync);
    }

    private async void OnOptionsClicked(object? sender, EventArgs e)
    {
        if (_viewModel.Exists)
            await RunActionAsync(ShowDeckOptionsAsync);
    }

    private async void OnStartDuePracticeClicked(
        object? sender, EventArgs e)
    {
        await RunActionAsync(
            () => OpenPracticeAsync(PracticeMode.DueCards));
    }

    private async void OnStartAllPracticeClicked(
        object? sender, EventArgs e)
    {
        await RunActionAsync(
            () => OpenPracticeAsync(PracticeMode.AllCards));
    }

    private async void OnContinuePracticeClicked(
        object? sender, EventArgs e)
    {
        await RunActionAsync(() => OpenPracticeAsync());
    }

    private async void OnAddCardClicked(object? sender, EventArgs e)
    {
        if (_viewModel.Exists)
        {
            await RunActionAsync(() =>
                _navigation.OpenCardEditorAsync(_viewModel.DeckId));
        }
    }

    private async void OnCardOptionsClicked(
        object? sender, EventArgs e)
    {
        object? parameter = sender switch
        {
            Button button => button.CommandParameter,
            ImageButton imageButton => imageButton.CommandParameter,
            _ => null
        };

        if (!_viewModel.Exists || parameter is not Guid cardId)
        {
            return;
        }

        await RunActionAsync(() => ShowCardOptionsAsync(cardId));
    }

    private async Task ShowDeckOptionsAsync()
    {
        string archiveOption = _viewModel.IsArchived
            ? "Restore deck"
            : "Archive deck";

        string? option = await DisplayActionSheetAsync(
            "Deck options",
            "Cancel",
            null,
            "Rename deck",
            "Import flashcards",
            "Share deck",
            archiveOption,
            "Delete deck");

        switch (option)
        {
            case "Rename deck":
                await RenameDeckAsync();
                break;

            case "Import flashcards":
                await _navigation.OpenImportAsync(_viewModel.DeckId);
                break;

            case "Share deck":
                await ShareDeckAsync();
                break;

            case "Delete deck":
                await DeleteDeckAsync();
                break;

            case "Archive deck":
            case "Restore deck":
                await ToggleArchiveAsync();
                break;
        }
    }

    private async Task ShowCardOptionsAsync(Guid cardId)
    {
        string? option = await DisplayActionSheetAsync(
            "Flashcard options",
            "Cancel",
            null,
            "Edit",
            "Delete");

        if (option is not ("Edit" or "Delete"))
            return;

        if (!_viewModel.CanModifyCard(cardId))
        {
            await DisplayAlertAsync(
                "Practice in progress",
                OperationMessages.GetMessage(
                    CardOperationResult.PracticeInProgress),
                "OK");

            return;
        }

        switch (option)
        {
            case "Edit":
                await _navigation.OpenCardEditorAsync(
                    _viewModel.DeckId, cardId);
                break;

            case "Delete":
                await DeleteCardAsync(cardId);
                break;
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

        await HandleDeckResultAsync(_viewModel.RenameDeck(name));
    }

    private async Task ToggleArchiveAsync()
    {
        if (!_viewModel.CanArchiveOrDelete)
        {
            await HandleDeckResultAsync(
                DeckOperationResult.PracticeInProgress);

            return;
        }

        DeckOperationResult result =
            _viewModel.SetArchived(!_viewModel.IsArchived);

        await HandleDeckResultAsync(result);
    }

    private async Task DeleteDeckAsync()
    {
        if (!_viewModel.CanArchiveOrDelete)
        {
            await HandleDeckResultAsync(
                DeckOperationResult.PracticeInProgress);

            return;
        }

        bool confirmed = await DisplayAlertAsync(
            "Delete deck",
            $"Delete \"{_viewModel.Name}\" and all its flashcards?",
            "Delete",
            "Cancel");

        if (!confirmed)
            return;

        DeckOperationResult result = _viewModel.DeleteDeck();

        if (result == DeckOperationResult.Success)
            await _navigation.GoBackAsync();
        else
            await HandleDeckResultAsync(result);
    }

    private async Task DeleteCardAsync(Guid cardId)
    {
        bool confirmed = await DisplayAlertAsync(
            "Delete flashcard",
            "Are you sure you want to delete this flashcard?",
            "Delete",
            "Cancel");

        if (!confirmed)
            return;

        CardOperationResult result = _viewModel.DeleteCard(cardId);

        if (result == CardOperationResult.Success)
            return;

        await DisplayAlertAsync(
            "Unable to delete flashcard",
            OperationMessages.GetMessage(result),
            "OK");

        if (result == CardOperationResult.DeckNotFound)
            await _navigation.GoBackAsync();
    }

    private async Task OpenPracticeAsync(PracticeMode? mode = null)
    {
        if (!_viewModel.Exists)
            return;

        if (mode.HasValue)
        {
            PracticeOperationResult result =
                _viewModel.StartPractice(mode.Value);

            if (result != PracticeOperationResult.Success)
            {
                await DisplayAlertAsync(
                    "Unable to start practice",
                    OperationMessages.GetMessage(result),
                    "OK");

                return;
            }
        }
        else if (!_viewModel.CanContinuePractice)
        {
            return;
        }

        await _navigation.OpenPracticeAsync();
    }

    private async Task ShareDeckAsync()
    {
        DeckImportData? data = _viewModel.GetExportData();

        if (data?.Cards is not { Count: > 0 })
        {
            await DisplayAlertAsync(
                "Cannot share deck",
                "The deck must contain at least one flashcard.",
                "OK");

            return;
        }

        try
        {
            string json = JsonDeckExportWriter.Write(data);

            if (json.Length > ImportViewModel.MaxJsonCharacters)
            {
                await DisplayAlertAsync(
                    "Cannot share deck",
                    "The exported JSON exceeds the import size limit.",
                    "OK");

                return;
            }

            string directory = Path.Combine(
                FileSystem.CacheDirectory,
                "sharing-root",
                "studydeck");

            Directory.CreateDirectory(directory);

            DeleteOldSharedFiles(directory);

            string exportDirectory = Path.Combine(
                directory,
                $"export-{Guid.NewGuid():N}");

            Directory.CreateDirectory(exportDirectory);

            string filePath = Path.Combine(
                exportDirectory,
                GetExportFileName(data.Name));

            await File.WriteAllTextAsync(filePath, json);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Share deck",
                File = new ShareFile(filePath, "application/json")
            });
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);

            await DisplayAlertAsync(
                "Share failed",
                "The deck could not be shared.",
                "OK");
        }
    }

    private static string GetExportFileName(string? deckName)
    {
        const string invalidCharacters = "<>:\"/\\|?*";
        char[] invalidFileNameChars = Path.GetInvalidFileNameChars();

        string name = string.Concat((deckName ?? string.Empty)
            .Select(character => char.IsControl(character) ||
                invalidCharacters.Contains(character) ||
                invalidFileNameChars.Contains(character)
                    ? '_'
                    : character))
            .Trim(' ', '.');

        const int maxNameLength = 60;

        if (name.Length > maxNameLength)
        {
            int length = char.IsHighSurrogate(name[maxNameLength - 1])
                ? maxNameLength - 1
                : maxNameLength;

            name = name[..length].TrimEnd(' ', '.');
        }

        if (string.IsNullOrWhiteSpace(name))
            name = "deck";

        return $"studydeck-{name}.json";
    }

    private static void DeleteOldSharedFiles(string directory)
    {
        try
        {
            DateTime cutoff = DateTime.UtcNow.AddDays(-1);

            foreach (string file in
                Directory.EnumerateFiles(directory, "studydeck-*.json"))
            {
                if (File.GetLastWriteTimeUtc(file) < cutoff)
                    File.Delete(file);
            }

            foreach (string exportDirectory in
                Directory.EnumerateDirectories(directory, "export-*"))
            {
                string name = Path.GetFileName(exportDirectory);

                if (Guid.TryParseExact(name[7..], "N", out _) &&
                    Directory.GetLastWriteTimeUtc(exportDirectory) < cutoff)
                {
                    Directory.Delete(exportDirectory, recursive: true);
                }
            }
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
        }
    }

    private async Task HandleDeckResultAsync(
        DeckOperationResult result)
    {
        if (result == DeckOperationResult.Success)
            return;

        await DisplayAlertAsync(
            "Unable to modify deck",
            OperationMessages.GetMessage(result),
            "OK");

        if (result == DeckOperationResult.DeckNotFound)
            await _navigation.GoBackAsync();
    }

    private async Task RunActionAsync(Func<Task> action)
    {
        if (_isBusy)
            return;

        _isBusy = true;

        try
        {
            await action();
        }
        finally
        {
            _isBusy = false;
        }
    }
}
