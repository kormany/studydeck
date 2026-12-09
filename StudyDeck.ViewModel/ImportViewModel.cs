using StudyDeck.Model;
using StudyDeck.Model.Import;
using StudyDeck.Persistence.Import;

namespace StudyDeck.ViewModel;

public class ImportViewModel : BindingSource
{
    private readonly StudyDeckModel _model;
    private readonly IDeckImportReader _importReader;

    private string _jsonContent = string.Empty;
    private string _errorMessage = string.Empty;

    private DeckImportData? _previewData;
    private bool _isImported;

    public Guid? DeckId { get; }

    public bool IsExistingDeck => DeckId.HasValue;

    public string Title => IsExistingDeck
        ? "Import flashcards"
        : "Import deck";

    public string ImportButtonText => IsExistingDeck
        ? "Import flashcards"
        : "Import deck";

    public string JsonContent
    {
        get => _jsonContent;
        set
        {
            value ??= string.Empty;

            if (_jsonContent == value)
                return;

            _jsonContent = value;

            OnPropertyChanged();

            ClearPreview();
            SetError(string.Empty);
        }
    }

    public string ErrorMessage => _errorMessage;

    public bool HasError =>
        !string.IsNullOrEmpty(ErrorMessage);

    public bool HasPreview => _previewData is not null;

    public string PreviewDeckName => !HasPreview
        ? string.Empty
        : DeckId.HasValue
            ? _model.FindDeck(DeckId.Value)?.Name ?? string.Empty
            : _previewData?.Name?.Trim() ?? string.Empty;

    public int PreviewCardCount =>
        _previewData?.Cards?.Count ?? 0;

    public IReadOnlyList<CardImportData?> PreviewCards =>
        _previewData?.Cards is { } cards
            ? cards
            : Array.Empty<CardImportData?>();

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
            !string.IsNullOrWhiteSpace(JsonContent);
    }

    private bool CanImport()
    {
        return !_isImported && HasPreview;
    }

    private void Preview()
    {
        if (!CanPreview())
            return;

        ClearPreview();
        SetError(string.Empty);

        DeckImportData? data;

        try
        {
            data = _importReader.Read(JsonContent);
        }
        catch (InvalidDataException)
        {
            SetError("The JSON content is invalid.");
            return;
        }

        ImportResult result =
            _model.ValidateImport(data, DeckId);

        if (result.Status != ImportOperationResult.Success)
        {
            SetError(GetErrorMessage(result));
            return;
        }

        _previewData = data;

        NotifyPreviewChanged();
    }

    private void Import()
    {
        if (!CanImport())
            return;

        SetError(string.Empty);

        ImportResult result =
            _model.ImportDeck(_previewData, DeckId);

        if (result.Status != ImportOperationResult.Success)
        {
            if (result.Status != ImportOperationResult.PersistenceFailed)
                ClearPreview();

            SetError(GetErrorMessage(result));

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

    private void SetError(string message)
    {
        if (_errorMessage == message)
            return;

        _errorMessage = message;

        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(HasError));
    }

    private string GetErrorMessage(ImportResult result)
    {
        string message = result.Status switch
        {
            ImportOperationResult.InvalidData =>
                "The import data is invalid.",

            ImportOperationResult.EmptyName =>
                "The deck name cannot be empty.",

            ImportOperationResult.DuplicateName =>
                "A deck with this name already exists.",

            ImportOperationResult.DeckNotFound =>
                "The selected deck no longer exists.",

            ImportOperationResult.NoCards =>
                "The import must contain at least one flashcard.",

            ImportOperationResult.InvalidCard =>
                "The flashcard is invalid.",

            ImportOperationResult.EmptyQuestion =>
                "The question cannot be empty.",

            ImportOperationResult.EmptyAnswer =>
                "The answer cannot be empty.",

            ImportOperationResult.DuplicateCard =>
                "An identical flashcard already exists.",

            ImportOperationResult.PersistenceFailed =>
                "The imported flashcards could not be saved.",

            _ => "An unexpected import error occurred."
        };

        return result.CardNumber.HasValue
            ? $"Card {result.CardNumber.Value}: {message}"
            : message;
    }
}