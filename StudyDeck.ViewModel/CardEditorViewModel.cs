using StudyDeck.Model;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.ViewModel;

public class CardEditorViewModel : BindingSource
{
    private readonly StudyDeckModel _model;

    private string _question = string.Empty;
    private string _answer = string.Empty;
    private bool _isSaved;

    public Guid DeckId { get; }

    public Guid? CardId { get; }

    public string DeckName { get; }

    public bool IsEditing => CardId.HasValue;

    public bool IsSaved => _isSaved;

    public bool Exists { get; }

    public string Title =>
        IsEditing ? "Edit card" : "Add card";

    public string SaveButtonText =>
        IsEditing ? "Save changes" : "Create card";

    public string Question
    {
        get => _question;
        set
        {
            if (SetProperty(ref _question, value ?? string.Empty))
                SaveCommand.OnCanExecuteChanged();
        }
    }

    public string Answer
    {
        get => _answer;
        set
        {
            if (SetProperty(ref _answer, value ?? string.Empty))
                SaveCommand.OnCanExecuteChanged();
        }
    }

    public DelegateCommand SaveCommand { get; }

    public event EventHandler<CardOperationResult>? SaveCompleted;

    public CardEditorViewModel(
        StudyDeckModel model,
        Guid deckId,
        Guid? cardId = null)
    {
        _model = model;

        DeckId = deckId;
        CardId = cardId;

        Deck? deck = _model.FindDeck(deckId);

        DeckName = deck?.Name ?? string.Empty;

        Flashcard? card = cardId.HasValue
            ? deck?.Cards.FirstOrDefault(card => card.Id == cardId)
            : null;

        Exists = deck is not null &&
            (!IsEditing || card is not null);

        if (card is not null)
        {
            _question = card.Question;
            _answer = card.Answer;
        }

        SaveCommand = new DelegateCommand(
            _ => Save(),
            _ => CanSave());
    }

    private bool CanSave()
    {
        return Exists &&
            !_isSaved &&
            !string.IsNullOrWhiteSpace(Question) &&
            !string.IsNullOrWhiteSpace(Answer);
    }

    private void Save()
    {
        if (!CanSave())
            return;

        CardOperationResult result = CardId is Guid cardId
            ? _model.UpdateCard(DeckId, cardId, Question, Answer)
            : _model.AddCard(DeckId, Question, Answer);

        if (result == CardOperationResult.Success)
        {
            _isSaved = true;
            SaveCommand.OnCanExecuteChanged();
        }

        SaveCompleted?.Invoke(this, result);
    }
}