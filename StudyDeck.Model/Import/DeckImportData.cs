namespace StudyDeck.Model.Import;

public class DeckImportData
{
    public string? Name { get; set; }

    public List<CardImportData?>? Cards { get; set; }
}