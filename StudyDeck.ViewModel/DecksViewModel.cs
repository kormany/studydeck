using System.Collections.ObjectModel;
using StudyDeck.Model;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.ViewModel;

public class DecksViewModel : BindingSource
{
    private readonly StudyDeckModel _model;

    private bool _showArchived;
    private DeckSortOrder _sortOrder;
    private bool _isActive;

    public ObservableCollection<Deck> Decks { get; } = [];

    public string ArchiveFilterText => ShowArchived ? "Archived" : "Active";

    public string SortOrderText => SortOrder switch
    {
        DeckSortOrder.NameDescending => "Name (Z–A)",
        DeckSortOrder.RecentlyUpdated => "Recently updated",
        _ => "Name (A–Z)"
    };

    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            if (SetProperty(ref _showArchived, value))
            {
                OnPropertyChanged(nameof(ArchiveFilterText));
                Refresh();
            }
        }
    }

    public DeckSortOrder SortOrder
    {
        get => _sortOrder;
        set
        {
            if (SetProperty(ref _sortOrder, value))
            {
                OnPropertyChanged(nameof(SortOrderText));
                Refresh();
            }
        }
    }

    public DecksViewModel(StudyDeckModel model)
    {
        _model = model;
        Refresh();
    }

    public void Activate()
    {
        if (_isActive)
            return;

        _isActive = true;
        _model.DecksChanged += OnDecksChanged;

        Refresh();
    }

    public void Deactivate()
    {
        if (!_isActive)
            return;

        _isActive = false;
        _model.DecksChanged -= OnDecksChanged;
    }

    public DeckOperationResult AddDeck(string? name)
    {
        DeckOperationResult result = _model.AddDeck(name);

        if (result == DeckOperationResult.Success)
            ShowArchived = false;

        return result;
    }

    public void Refresh()
    {
        IEnumerable<Deck> decks = _model.Decks
            .Where(deck => deck.IsArchived == ShowArchived);

        StringComparer nameComparer =
            StringComparer.CurrentCultureIgnoreCase;

        List<Deck> sortedDecks = SortOrder switch
        {
            DeckSortOrder.NameDescending => decks
                .OrderByDescending(deck => deck.Name, nameComparer)
                .ToList(),

            DeckSortOrder.RecentlyUpdated => decks
                .OrderByDescending(deck => deck.UpdatedAt)
                .ThenBy(deck => deck.Name, nameComparer)
                .ToList(),

            _ => decks
                .OrderBy(deck => deck.Name, nameComparer)
                .ToList()
        };

        Decks.Clear();

        foreach (Deck deck in sortedDecks)
            Decks.Add(deck);
    }

    private void OnDecksChanged(object? sender, EventArgs e)
    {
        Refresh();
    }
}
