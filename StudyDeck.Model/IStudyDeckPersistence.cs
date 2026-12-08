using StudyDeck.Model.Entities;

namespace StudyDeck.Model;

public interface IStudyDeckPersistence
{
    StudyDeckData Load();

    void Save(StudyDeckData data);
}