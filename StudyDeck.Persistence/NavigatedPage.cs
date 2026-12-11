using StudyDeck.Persistence.Entities;

namespace StudyDeck.Persistence;

public class NavigatedPage
{
    public string PageName { get; set; } = string.Empty;

    public Guid? DeckId { get; set; }

    public Guid? CardId { get; set; }

    public Guid? SessionId { get; set; }

    public Guid DataVersion { get; set; }

    public bool ShowArchived { get; set; }

    public int SortOrder { get; set; }

    public string? Question { get; set; }

    public string? Answer { get; set; }

    public string? JsonContent { get; set; }

    public bool HasPreview { get; set; }

    public PracticeSession? ResultsSession { get; set; }
}