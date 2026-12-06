using StudyDeck.Model;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class DeckDetailsPage : ContentPage
{
    private readonly DeckDetailsViewModel _viewModel;

    public DeckDetailsPage(DeckDetailsViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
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
        await Navigation.PopAsync();
    }

    private async void OnOptionsClicked(object? sender, EventArgs e)
    {
        if (!_viewModel.Exists)
            return;

        string archiveOption = _viewModel.IsArchived
            ? "Restore deck"
            : "Archive deck";

        string? selectedOption = await DisplayActionSheetAsync(
            "Deck options",
            "Cancel",
            null,
            "Rename deck",
            archiveOption,
            "Delete deck");

        if (selectedOption == "Rename deck")
        {
            await RenameDeckAsync();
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
        }
    }
}