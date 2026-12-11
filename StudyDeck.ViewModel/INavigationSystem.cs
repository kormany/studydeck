using StudyDeck.Persistence.Entities;

namespace StudyDeck.ViewModel;

public interface INavigationSystem
{
    Task OpenDecksAsync();
    Task OpenSettingsAsync();

    Task OpenDeckDetailsAsync(Guid deckId);

    Task OpenCardEditorAsync(Guid deckId, Guid? cardId = null);

    Task OpenImportAsync(Guid? deckId = null);

    Task OpenPracticeAsync();

    Task ShowResultsAsync(PracticeSession session);

    Task GoBackAsync();
}