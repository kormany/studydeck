using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Persistence.TextJSON;

public class JsonStudyDeckPersistence : IStudyDeckPersistence
{
    private readonly string _filePath;
    private readonly string _navigationFilePath;

    public JsonStudyDeckPersistence(string filePath)
    {
        _filePath = Path.GetFullPath(filePath);

        _navigationFilePath = Path.Combine(
            Path.GetDirectoryName(_filePath)!,
            "navigation.json");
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
            return new StudyDeckData { Decks = new() };
        }
        catch (DirectoryNotFoundException)
        {
            return new StudyDeckData { Decks = new() };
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
        WriteFile(
            _filePath,
            data,
            StudyDeckJsonContext.Default.StudyDeckData);
    }

    public List<NavigatedPage> LoadNavigationStack()
    {
        try
        {
            using FileStream stream =
                File.OpenRead(_navigationFilePath);

            return JsonSerializer.Deserialize(
                stream,
                StudyDeckJsonContext.Default.NavigationStack)
                ?? new();
        }
        catch (FileNotFoundException)
        {
            return new();
        }
        catch (DirectoryNotFoundException)
        {
            return new();
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "The stored navigation state is invalid.",
                exception);
        }
    }

    public void SaveNavigationStack(List<NavigatedPage> pages)
    {
        WriteFile(
            _navigationFilePath,
            pages,
            StudyDeckJsonContext.Default.NavigationStack);
    }

    private void WriteFile<T>(
        string filePath,
        T data,
        JsonTypeInfo<T> typeInfo)
    {
        Directory.CreateDirectory(
            Path.GetDirectoryName(filePath)!);

        string temporaryFilePath = filePath + ".tmp";

        using (FileStream stream = File.Create(temporaryFilePath))
        {
            JsonSerializer.Serialize(stream, data, typeInfo);
            stream.Flush(flushToDisk: true);
        }

        File.Move(
            temporaryFilePath,
            filePath,
            overwrite: true);
    }
}