using System.Text.Json;
using StudyDeck.Persistence.Import;

namespace StudyDeck.Persistence.TextJSON;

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