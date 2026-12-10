using System.Text;
using StudyDeck.ViewModel;

namespace StudyDeck.Views;

public partial class ImportPage : ContentPage
{
    private const int MaxFileCharacters = 1_000_000;

    private readonly ImportViewModel _viewModel;
    private readonly INavigationSystem _navigation;

    private bool _isPickingFile;
    private bool _isClosing;

    public ImportPage(
    ImportViewModel viewModel,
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

        _viewModel.ImportCompleted += OnImportCompleted;
    }

    protected override void OnDisappearing()
    {
        _viewModel.ImportCompleted -= OnImportCompleted;

        base.OnDisappearing();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_isPickingFile || _isClosing)
            return true;

        return base.OnBackButtonPressed();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await CloseAsync();
    }

    private async void OnChooseFileClicked(
        object? sender, EventArgs e)
    {
        if (_isPickingFile || _isClosing)
            return;

        _isPickingFile = true;
        PageContent.IsEnabled = false;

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

            using Stream stream = await file.OpenReadAsync();
            using StreamReader reader = new(stream);

            StringBuilder content = new();
            char[] buffer = new char[4096];

            int charactersRead;

            while ((charactersRead =
                await reader.ReadAsync(buffer.AsMemory())) > 0)
            {
                if (content.Length + charactersRead >
                    MaxFileCharacters)
                {
                    await DisplayAlertAsync(
                        "File too large",
                        "The selected JSON file is too large.",
                        "OK");

                    return;
                }

                content.Append(buffer, 0, charactersRead);
            }

            _viewModel.JsonContent = content.ToString();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);

            await DisplayAlertAsync(
                "File error",
                "The selected file could not be opened.",
                "OK");
        }
        finally
        {
            PageContent.IsEnabled = true;
            _isPickingFile = false;
        }
    }

    private async void OnImportCompleted(
        object? sender, EventArgs e)
    {
        await CloseAsync();
    }

    private async Task CloseAsync()
    {
        if (_isClosing || _isPickingFile)
            return;

        _isClosing = true;

        try
        {
            await _navigation.GoBackAsync();
        }
        finally
        {
            _isClosing = false;
        }
    }
}