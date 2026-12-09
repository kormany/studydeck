namespace StudyDeck.Persistence.Import;

public interface IDeckImportReader
{
    DeckImportData? Read(string content);
}