using System.Collections.ObjectModel;
using StudyDeck.Model;
using StudyDeck.Model.Entities;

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

    public DeckDetailsViewModel(StudyDeckModel model, Guid deckId)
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
        _isActive = true;

        RefreshDeck();
    }

    public void Deactivate()
    {
        if (!_isActive)
            return;

        _model.DecksChanged -= OnDecksChanged;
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

    private void OnDecksChanged(object? sender, EventArgs e)
    {
        RefreshDeck();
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
}