namespace StudyDeck.Model.Import;

public interface IDeckImportReader
{
    DeckImportData? Read(string content);
}