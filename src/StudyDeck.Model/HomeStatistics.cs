namespace StudyDeck.Model;

public record DeckSummary(
    Guid Id,
    string Name,
    int DueCardCount,
    DateTime? LastPracticedAt);

public record HomeStatistics(
    int ActiveDeckCount,
    int CardCount,
    int DueCardCount,
    int DueDeckCount,
    IReadOnlyList<DeckSummary> DueDecks,
    IReadOnlyList<DeckSummary> RecentlyPracticedDecks);