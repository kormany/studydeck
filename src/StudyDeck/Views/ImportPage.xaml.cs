using System.Diagnostics;
using System.Text;
using Microsoft.Maui.Storage;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class ImportPage : ContentPage
{
    private readonly ImportViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    private bool _isBusy;

    public ImportPage(
        ImportViewModel viewModel,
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

        _viewModel.ImportCompleted += OnImportCompleted;
    }

    protected override void OnDisappearing()
    {
        _viewModel.ImportCompleted -= OnImportCompleted;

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

    private async void OnChooseFileClicked(
        object? sender, EventArgs e)
    {
        await RunActionAsync(ChooseFileAsync);
    }

    private async void OnImportCompleted(
        object? sender, EventArgs e)
    {
        await RunActionAsync(_navigation.CompleteImportAsync);
    }

    private async Task ChooseFileAsync()
    {
        try
        {
            FileResult? file = await FilePicker.Default.PickAsync(
                new PickOptions
                {
                    PickerTitle = "Choose JSON file"
                });

            if (file is null)
                return;

            if (!file.FileName.EndsWith(
                ".json", StringComparison.OrdinalIgnoreCase))
            {
                await DisplayAlertAsync(
                    "Invalid file",
                    "Please select a JSON file.",
                    "OK");

                return;
            }

            string? content = await ReadFileAsync(file);

            if (content is null)
            {
                await DisplayAlertAsync(
                    "File too large",
                    "The selected JSON file is too large.",
                    "OK");

                return;
            }

            _viewModel.JsonContent = content;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);

            await DisplayAlertAsync(
                "File error",
                "The selected file could not be opened.",
                "OK");
        }
    }

    private static async Task<string?> ReadFileAsync(FileResult file)
    {
        using Stream stream = await file.OpenReadAsync();
        using StreamReader reader = new(stream);

        StringBuilder content = new();
        char[] buffer = new char[4096];

        int charactersRead;

        while ((charactersRead =
            await reader.ReadAsync(buffer.AsMemory())) > 0)
        {
            if (content.Length + charactersRead >
                ImportViewModel.MaxJsonCharacters)
            {
                return null;
            }

            content.Append(buffer, 0, charactersRead);
        }

        return content.ToString();
    }

    private async Task RunActionAsync(Func<Task> action)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        PageContent.IsEnabled = false;

        try
        {
            await action();
        }
        finally
        {
            PageContent.IsEnabled = true;
            _isBusy = false;
        }
    }
}