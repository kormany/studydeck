using StudyDeck.Model;
using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;
using StudyDeck.Persistence.Import;

namespace StudyDeck.ViewModel;

public class DeckDetailsViewModel : BindingSource
{
    private readonly StudyDeckModel _model;

    private Deck? _deck;
    private bool _isActive;

    public Guid DeckId { get; }

    public string Name => _deck?.Name ?? string.Empty;

    public bool Exists => _deck is not null;

    public bool IsArchived => _deck?.IsArchived ?? false;

    public IReadOnlyList<Flashcard> Cards { get; private set; } = [];

    public int CardCount => Cards.Count;

    public int DueCardCount =>
        _model.GetDueCardCount(DeckId);

    public bool CanContinuePractice =>
        _model.IsDeckInActivePractice(DeckId);

    public bool CanStartDuePractice =>
        Exists &&
        !IsArchived &&
        !_model.HasActivePractice &&
        DueCardCount > 0;

    public bool CanStartAllPractice =>
        Exists &&
        !IsArchived &&
        !_model.HasActivePractice &&
        CardCount > 0;

    public bool IsStartPracticeVisible => !CanContinuePractice;

    public bool CanArchiveOrDelete =>
        Exists && !CanContinuePractice;

    public string PracticeStatusText
    {
        get
        {
            if (IsArchived)
                return "Archived decks cannot be practiced.";

            if (CanContinuePractice)
                return "You have an unfinished practice session.";

            if (_model.HasActivePractice)
                return "Another practice session is already active.";

            if (CardCount == 0)
                return "Add flashcards to start practicing.";

            if (DueCardCount == 0)
                return "No flashcards are due for review.";

            return string.Empty;
        }
    }

    public bool HasPracticeStatus =>
        !string.IsNullOrEmpty(PracticeStatusText);

    public DeckDetailsViewModel(
        StudyDeckModel model,
        Guid deckId)
    {
        _model = model;
        DeckId = deckId;

        Refresh();
    }

    public void Activate()
    {
        if (_isActive)
            return;

        _isActive = true;

        _model.DecksChanged += OnDecksChanged;
        _model.PracticeChanged += OnPracticeChanged;

        Refresh();
    }

    public void Deactivate()
    {
        if (!_isActive)
            return;

        _isActive = false;

        _model.DecksChanged -= OnDecksChanged;
        _model.PracticeChanged -= OnPracticeChanged;
    }

    public DeckOperationResult RenameDeck(string? name)
    {
        return _model.RenameDeck(DeckId, name);
    }

    public DeckOperationResult SetArchived(bool isArchived)
    {
        return _model.SetDeckArchived(DeckId, isArchived);
    }

    public DeckOperationResult DeleteDeck()
    {
        return _model.DeleteDeck(DeckId);
    }

    public CardOperationResult DeleteCard(Guid cardId)
    {
        return _model.DeleteCard(DeckId, cardId);
    }

    public bool CanModifyCard(Guid cardId)
    {
        return !_model.IsCardInActivePractice(DeckId, cardId);
    }

    public DeckImportData? GetExportData()
    {
        return _model.GetDeckExportData(DeckId);
    }

    public PracticeOperationResult StartPractice(PracticeMode mode)
    {
        return _model.StartPractice(DeckId, mode);
    }

    public void Refresh()
    {
        _deck = _model.FindDeck(DeckId);
        Cards = _deck?.Cards.ToList() ?? [];

        OnPropertyChanged(string.Empty);
    }

    public void RefreshPracticeState()
    {
        OnPropertyChanged(nameof(DueCardCount));
        OnPropertyChanged(nameof(CanContinuePractice));
        OnPropertyChanged(nameof(CanStartDuePractice));
        OnPropertyChanged(nameof(CanStartAllPractice));
        OnPropertyChanged(nameof(IsStartPracticeVisible));
        OnPropertyChanged(nameof(CanArchiveOrDelete));
        OnPropertyChanged(nameof(PracticeStatusText));
        OnPropertyChanged(nameof(HasPracticeStatus));
    }

    private void OnDecksChanged(object? sender, EventArgs e)
    {
        Refresh();
    }

    private void OnPracticeChanged(object? sender, EventArgs e)
    {
        RefreshPracticeState();
    }
}