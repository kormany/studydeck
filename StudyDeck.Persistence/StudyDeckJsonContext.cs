using System.Text.Json.Serialization;
using StudyDeck.Model.Entities;
using StudyDeck.Model.Import;

namespace StudyDeck.Persistence;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(StudyDeckData))]
[JsonSerializable(typeof(DeckImportData))]
internal partial class StudyDeckJsonContext : JsonSerializerContext
{
}