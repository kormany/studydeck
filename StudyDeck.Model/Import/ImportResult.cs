namespace StudyDeck.Model.Import;

public record ImportResult(
    ImportOperationResult Status,
    int? CardNumber = null);