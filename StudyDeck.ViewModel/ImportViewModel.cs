using StudyDeck.Model;
using StudyDeck.Model.Import;
using StudyDeck.Persistence.Import;

namespace StudyDeck.ViewModel;

public class ImportViewModel : BindingSource
{
    public const int MaxJsonCharacters = 1_000_000;

    private readonly StudyDeckModel _model;
    private readonly IDeckImportReader _importReader;

    private string _jsonContent = string.Empty;
    private string _errorMessage = string.Empty;

    private DeckImportData? _previewData;
    private bool _isImported;

    public Guid? DeckId { get; }

    public bool IsImported => _isImported;

    public string Title => DeckId.HasValue
        ? "Import flashcards"
        : "Import deck";

    public string JsonContent
    {
        get => _jsonContent;
        set
        {
            if (!SetProperty(ref _jsonContent, value ?? string.Empty))
                return;

            ErrorMessage = JsonContent.Length > MaxJsonCharacters
                ? "The JSON content is too large."
                : string.Empty;

            ClearPreview();
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError =>
        !string.IsNullOrEmpty(ErrorMessage);

    public bool HasPreview => _previewData is not null;

    public string PreviewDeckName
    {
        get
        {
            if (_previewData is null)
                return string.Empty;

            return DeckId is Guid deckId
                ? _model.FindDeck(deckId)?.Name ?? string.Empty
                : _previewData.Name?.Trim() ?? string.Empty;
        }
    }

    public int PreviewCardCount =>
        _previewData?.Cards?.Count ?? 0;

    public IReadOnlyList<CardImportData?> PreviewCards =>
        _previewData?.Cards is { } cards ? cards : [];

    public DelegateCommand PreviewCommand { get; }

    public DelegateCommand ImportCommand { get; }

    public event EventHandler? ImportCompleted;

    public ImportViewModel(
        StudyDeckModel model,
        IDeckImportReader importReader,
        Guid? deckId = null)
    {
        _model = model;
        _importReader = importReader;

        DeckId = deckId;

        PreviewCommand = new DelegateCommand(
            _ => Preview(),
            _ => CanPreview());

        ImportCommand = new DelegateCommand(
            _ => Import(),
            _ => CanImport());
    }

    private bool CanPreview()
    {
        return !_isImported &&
            !string.IsNullOrWhiteSpace(JsonContent) &&
            JsonContent.Length <= MaxJsonCharacters;
    }

    private bool CanImport()
    {
        return !_isImported && HasPreview;
    }

    private void Preview()
    {
        if (!CanPreview())
            return;

        ErrorMessage = string.Empty;
        ClearPreview();

        DeckImportData? data;

        try
        {
            data = _importReader.Read(JsonContent);
        }
        catch (InvalidDataException)
        {
            ErrorMessage = "The JSON content is invalid.";
            return;
        }

        ImportResult result = _model.ValidateImport(data, DeckId);

        if (result.Status != ImportOperationResult.Success)
        {
            ErrorMessage = OperationMessages.GetMessage(result);
            return;
        }

        _previewData = data;

        NotifyPreviewChanged();
    }

    private void Import()
    {
        if (!CanImport())
            return;

        ErrorMessage = string.Empty;

        ImportResult result = _model.ImportDeck(_previewData, DeckId);

        if (result.Status != ImportOperationResult.Success)
        {
            if (result.Status != ImportOperationResult.PersistenceFailed)
                ClearPreview();

            ErrorMessage = OperationMessages.GetMessage(result);

            return;
        }

        _isImported = true;

        NotifyPreviewChanged();

        ImportCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void ClearPreview()
    {
        _previewData = null;
        NotifyPreviewChanged();
    }

    private void NotifyPreviewChanged()
    {
        OnPropertyChanged(nameof(HasPreview));
        OnPropertyChanged(nameof(PreviewDeckName));
        OnPropertyChanged(nameof(PreviewCardCount));
        OnPropertyChanged(nameof(PreviewCards));

        PreviewCommand.OnCanExecuteChanged();
        ImportCommand.OnCanExecuteChanged();
    }
}