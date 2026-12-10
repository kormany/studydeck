using System.Collections.ObjectModel;
using StudyDeck.Model;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.ViewModel;

public class DecksViewModel : BindingSource
{
    private readonly StudyDeckModel _model;

    private string _searchText = string.Empty;
    private bool _showArchived;
    private DeckSortOrder _sortOrder = DeckSortOrder.NameAscending;
    private bool _isActive;

    public ObservableCollection<Deck> Decks { get; } = new();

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
            RefreshDecks();
        }
    }

    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            if (_showArchived == value)
                return;

            _showArchived = value;

            OnPropertyChanged();
            RefreshDecks();
        }
    }

    public DeckSortOrder SortOrder
    {
        get => _sortOrder;
        set
        {
            if (_sortOrder == value)
                return;

            _sortOrder = value;

            OnPropertyChanged();
            RefreshDecks();
        }
    }

    public DecksViewModel(StudyDeckModel model)
    {
        _model = model;
        RefreshDecks();
    }

    public DeckOperationResult AddDeck(string? name)
    {
        return _model.AddDeck(name);
    }

    private void OnDecksChanged(object? sender, EventArgs e)
    {
        RefreshDecks();
    }

    private void RefreshDecks()
    {
        IEnumerable<Deck> decks = _model.Decks
            .Where(deck => deck.IsArchived == ShowArchived)
            .Where(deck => deck.Name.Contains(
                SearchText.Trim(),
                StringComparison.OrdinalIgnoreCase));

        decks = SortOrder switch
        {
            DeckSortOrder.NameDescending => decks.OrderByDescending(
                deck => deck.Name,
                StringComparer.CurrentCultureIgnoreCase),

            _ => decks.OrderBy(
                deck => deck.Name,
                StringComparer.CurrentCultureIgnoreCase)
        };

        Decks.Clear();

        foreach (Deck deck in decks)
            Decks.Add(deck);
    }

    public void Activate()
    {
        if (_isActive)
            return;

        _model.DecksChanged += OnDecksChanged;
        _isActive = true;

        RefreshDecks();
    }

    public void Deactivate()
    {
        if (!_isActive)
            return;

        _model.DecksChanged -= OnDecksChanged;
        _isActive = false;
    }
}