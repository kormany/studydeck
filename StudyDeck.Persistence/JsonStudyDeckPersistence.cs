using System.Text.Json;
using StudyDeck.Model;
using StudyDeck.Model.Entities;

namespace StudyDeck.Persistence;

public class JsonStudyDeckPersistence : IStudyDeckPersistence
{
    private readonly string _filePath;

    public JsonStudyDeckPersistence(string filePath)
    {
        _filePath = Path.GetFullPath(filePath);
    }

    public StudyDeckData Load()
    {
        try
        {
            using FileStream stream = File.OpenRead(_filePath);

            StudyDeckData? data = JsonSerializer.Deserialize(
                stream,
                StudyDeckJsonContext.Default.StudyDeckData);

            if (data is null || data.Decks is null)
                throw new InvalidDataException(
                    "The stored application data is invalid.");

            return data;
        }
        catch (FileNotFoundException)
        {
            return new StudyDeckData
            {
                Decks = new()
            };
        }
        catch (DirectoryNotFoundException)
        {
            return new StudyDeckData
            {
                Decks = new()
            };
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "The stored application data is invalid.",
                exception);
        }
    }

    public void Save(StudyDeckData data)
    {
        string directory = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(directory);

        string temporaryFilePath = _filePath + ".tmp";

        using (FileStream stream = File.Create(temporaryFilePath))
        {
            JsonSerializer.Serialize(
                stream,
                data,
                StudyDeckJsonContext.Default.StudyDeckData);

            stream.Flush(flushToDisk: true);
        }

        File.Move(
            temporaryFilePath,
            _filePath,
            overwrite: true);
    }
}