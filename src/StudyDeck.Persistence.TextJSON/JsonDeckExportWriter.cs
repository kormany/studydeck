using System.Text.Json;
using StudyDeck.Persistence.Import;

namespace StudyDeck.Persistence.TextJSON;

public static class JsonDeckExportWriter
{
    public static string Write(DeckImportData data)
    {
        return JsonSerializer.Serialize(
            data,
            StudyDeckJsonContext.Default.DeckImportData);
    }
}