using System.Text.Json;
using StudyDeck.Model.Import;

namespace StudyDeck.Persistence;

public class JsonDeckImportReader : IDeckImportReader
{
    public DeckImportData? Read(string content)
    {
        try
        {
            return JsonSerializer.Deserialize(
                content,
                StudyDeckJsonContext.Default.DeckImportData);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "The JSON content is invalid.",
                exception);
        }
    }
}