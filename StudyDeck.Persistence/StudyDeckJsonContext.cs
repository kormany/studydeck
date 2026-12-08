using System.Text.Json.Serialization;
using StudyDeck.Model.Entities;

namespace StudyDeck.Persistence;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(StudyDeckData))]
internal partial class StudyDeckJsonContext : JsonSerializerContext
{
}