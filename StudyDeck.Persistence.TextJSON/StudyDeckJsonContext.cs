using System.Text.Json.Serialization;
using StudyDeck.Persistence.Entities;
using StudyDeck.Persistence.Import;

namespace StudyDeck.Persistence.TextJSON;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(StudyDeckData))]
[JsonSerializable(typeof(DeckImportData))]
[JsonSerializable(
    typeof(List<NavigatedPage>),
    TypeInfoPropertyName = "NavigationStack")]
internal partial class StudyDeckJsonContext : JsonSerializerContext
{
}