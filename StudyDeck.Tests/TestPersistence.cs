using System.Text.Json;
using StudyDeck.Persistence;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Tests;

internal sealed class TestPersistence : IStudyDeckPersistence
{
    private string _data = JsonSerializer.Serialize(new StudyDeckData { Decks = [] });
    private string _navigation = "[]";

    public bool FailOnSave { get; set; }

    public StudyDeckData Load()
    {
        return JsonSerializer.Deserialize<StudyDeckData>(_data)!;
    }

    public void Save(StudyDeckData data)
    {
        if (FailOnSave)
            throw new IOException("Simulated save failure.");

        _data = JsonSerializer.Serialize(data);
    }

    public List<NavigatedPage> LoadNavigationStack()
    {
        return JsonSerializer.Deserialize<List<NavigatedPage>>(_navigation)!;
    }

    public void SaveNavigationStack(List<NavigatedPage> pages)
    {
        if (FailOnSave)
            throw new IOException("Simulated save failure.");

        _navigation = JsonSerializer.Serialize(pages);
    }
}
