using StudyDeck.Persistence.Entities;

namespace StudyDeck.Persistence;

public interface IStudyDeckPersistence
{
    StudyDeckData Load();

    void Save(StudyDeckData data);

    List<NavigatedPage> LoadNavigationStack();

    void SaveNavigationStack(List<NavigatedPage> pages);
}