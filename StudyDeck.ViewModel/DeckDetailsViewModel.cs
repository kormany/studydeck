using System.Collections.ObjectModel;
using StudyDeck.Model;
using StudyDeck.Persistence.Entities;
using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Import;

namespace StudyDeck.ViewModel;

public class DeckDetailsViewModel : BindingSource
{
    private readonly StudyDeckModel _model;

    private Deck? _deck;
    private bool _isActive;
    private string _searchText = string.Empty;

    public Guid DeckId { get; }

    public string Name => _deck?.Name ?? string.Empty;

    public DateTime? CreatedAt => _deck?.CreatedAt.ToLocalTime();

    public DateTime? UpdatedAt => _deck?.UpdatedAt.ToLocalTime();

    public bool IsArchived => _deck?.IsArchived ?? false;

    public bool Exists => _deck is not null;

    public int CardCount => _deck?.Cards.Count ?? 0;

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

    public DeckImportData? GetExportData()
    {
        return _model.GetDeckExportData(DeckId);
    }

    public bool IsStartPracticeVisible =>
        !CanContinuePractice;

    public string PracticeStatusText
    {
        get
        {
            if (IsArchived)
                return "Archived decks cannot be practiced.";

            if (CanContinuePractice)
                return "You have an unfinished practice session.";

            if (_model.HasActivePractice)
                return "Another deck has an active practice session.";

            if (CardCount == 0)
                return "Add flashcards to start practicing.";

            if (DueCardCount == 0)
                return "No flashcards are due for review.";

            return string.Empty;
        }
    }

    public bool HasPracticeStatus =>
        !string.IsNullOrEmpty(PracticeStatusText);

    public ObservableCollection<Flashcard> Cards { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            value ??= string.Empty;

            if (_searchText == value)
                return;

            _searchText = value;

            OnPropertyChanged();

            RefreshCards();
        }
    }

    public DeckDetailsViewModel(
        StudyDeckModel model,
        Guid deckId)
    {
        _model = model;
        DeckId = deckId;

        RefreshDeck();
    }

    public void Activate()
    {
        if (_isActive)
            return;

        _model.DecksChanged += OnDecksChanged;
        _model.PracticeChanged += OnPracticeChanged;

        _isActive = true;

        RefreshDeck();
    }

    public void Deactivate()
    {
        if (!_isActive)
            return;

        _model.DecksChanged -= OnDecksChanged;
        _model.PracticeChanged -= OnPracticeChanged;

        _isActive = false;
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

    public PracticeOperationResult StartPractice(PracticeMode mode)
    {
        return _model.StartPractice(DeckId, mode);
    }

    private void OnDecksChanged(object? sender, EventArgs e)
    {
        RefreshDeck();
    }

    private void OnPracticeChanged(object? sender, EventArgs e)
    {
        RefreshPracticeState();
    }

    private void RefreshDeck()
    {
        _deck = _model.FindDeck(DeckId);

        RefreshCards();

        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(CreatedAt));
        OnPropertyChanged(nameof(UpdatedAt));
        OnPropertyChanged(nameof(IsArchived));
        OnPropertyChanged(nameof(Exists));
        OnPropertyChanged(nameof(CardCount));

        RefreshPracticeState();
    }

    private void RefreshCards()
    {
        Cards.Clear();

        if (_deck is null)
            return;

        string searchText = SearchText.Trim();

        IEnumerable<Flashcard> filteredCards = _deck.Cards.Where(card =>
            card.Question.Contains(
                searchText, StringComparison.OrdinalIgnoreCase) ||
            card.Answer.Contains(
                searchText, StringComparison.OrdinalIgnoreCase));

        foreach (Flashcard card in filteredCards)
        {
            Cards.Add(card);
        }
    }

    private void RefreshPracticeState()
    {
        OnPropertyChanged(nameof(DueCardCount));
        OnPropertyChanged(nameof(CanContinuePractice));
        OnPropertyChanged(nameof(CanStartDuePractice));
        OnPropertyChanged(nameof(CanStartAllPractice));
        OnPropertyChanged(nameof(IsStartPracticeVisible));
        OnPropertyChanged(nameof(PracticeStatusText));
        OnPropertyChanged(nameof(HasPracticeStatus));
    }
}