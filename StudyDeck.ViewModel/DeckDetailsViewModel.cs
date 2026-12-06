using System.Collections.ObjectModel;
using StudyDeck.Model;
using StudyDeck.Model.Entities;

namespace StudyDeck.ViewModel;

public class DeckDetailsViewModel : BindingSource
{
    private readonly StudyDeckModel _model;
    private Deck? _deck;
    private bool _isActive;

    public Guid DeckId { get; }

    public string Name => _deck?.Name ?? string.Empty;

    public DateTime? CreatedAt => _deck?.CreatedAt.ToLocalTime();

    public DateTime? UpdatedAt => _deck?.UpdatedAt.ToLocalTime();

    public bool IsArchived => _deck?.IsArchived ?? false;

    public bool Exists => _deck is not null;

    public int CardCount => Cards.Count;

    public ObservableCollection<Flashcard> Cards { get; } = new();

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

    private void OnDecksChanged(object? sender, EventArgs e)
    {
        RefreshDeck();
    }

    private void RefreshDeck()
    {
        _deck = _model.FindDeck(DeckId);

        Cards.Clear();

        if (_deck is not null)
        {
            foreach (Flashcard card in _deck.Cards)
                Cards.Add(card);
        }

        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(CreatedAt));
        OnPropertyChanged(nameof(UpdatedAt));
        OnPropertyChanged(nameof(IsArchived));
        OnPropertyChanged(nameof(Exists));
        OnPropertyChanged(nameof(CardCount));
    }
}