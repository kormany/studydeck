using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model;

public partial class StudyDeckModel
{
    public HomeStatistics GetHomeStatistics()
    {
        DateTime now = DateTime.UtcNow;

        List<Deck> activeDecks = _decks
            .Where(deck => !deck.IsArchived)
            .ToList();

        List<DeckSummary> summaries = activeDecks
            .Select(deck => new DeckSummary(
                deck.Id,
                deck.Name,
                deck.Cards.Count(card => card.NextReviewAt <= now),
                deck.LastPracticedAt))
            .ToList();

        List<DeckSummary> dueDecks = summaries
            .Where(deck => deck.DueCardCount > 0)
            .OrderByDescending(deck => deck.DueCardCount)
            .ThenBy(deck => deck.Name)
            .ToList();

        List<DeckSummary> recentlyPracticedDecks = summaries
            .Where(deck => deck.LastPracticedAt.HasValue)
            .OrderByDescending(deck => deck.LastPracticedAt)
            .Take(3)
            .ToList();

        return new HomeStatistics(
            activeDecks.Count,
            activeDecks.Sum(deck => deck.Cards.Count),
            summaries.Sum(deck => deck.DueCardCount),
            dueDecks.Count,
            dueDecks.Take(5).ToList(),
            recentlyPracticedDecks);
    }
}