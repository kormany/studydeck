using StudyDeck.Model;
using StudyDeck.Model.Import;
using StudyDeck.Persistence.Entities;
using StudyDeck.Persistence.Import;

namespace StudyDeck.Tests;

public class ImportTests
{
    [Fact]
    public void ValidImportCreatesDeckWithCards()
    {
        var persistence = new TestPersistence();
        var model = new StudyDeckModel(persistence);
        var data = new DeckImportData
        {
            Name = " Biology ",
            Cards =
            [
                new CardImportData { Question = " Question 1 ", Answer = " Answer 1 " },
                new CardImportData { Question = "Question 2", Answer = "Answer 2" }
            ]
        };

        Assert.Equal(ImportOperationResult.Success, model.ImportDeck(data).Status);

        Deck deck = Assert.Single(new StudyDeckModel(persistence).Decks);
        Assert.Equal("Biology", deck.Name);
        Assert.Equal(2, deck.Cards.Count);
        Assert.Equal("Question 1", deck.Cards[0].Question);
        Assert.Equal("Answer 1", deck.Cards[0].Answer);
    }

    [Fact]
    public void InvalidImportDoesNotCreatePartialDeck()
    {
        var model = new StudyDeckModel(new TestPersistence());
        var data = new DeckImportData
        {
            Name = "Biology",
            Cards =
            [
                new CardImportData { Question = "Question 1", Answer = "Answer 1" },
                new CardImportData { Question = "Question 2", Answer = " " }
            ]
        };

        ImportResult result = model.ImportDeck(data);

        Assert.Equal(ImportOperationResult.EmptyAnswer, result.Status);
        Assert.Equal<int?>(2, result.CardNumber);
        Assert.Empty(model.Decks);
    }

    [Fact]
    public void ImportIntoExistingDeckRejectsDuplicateCard()
    {
        var model = new StudyDeckModel(new TestPersistence());
        Assert.Equal(DeckOperationResult.Success, model.AddDeck("Biology"));
        Deck deck = Assert.Single(model.Decks);
        Assert.Equal(CardOperationResult.Success, model.AddCard(deck.Id, "Question", "Answer"));
        var data = new DeckImportData
        {
            Cards = [new CardImportData { Question = "Question", Answer = "Answer" }]
        };

        ImportResult result = model.ImportDeck(data, deck.Id);

        Assert.Equal(ImportOperationResult.DuplicateCard, result.Status);
        Assert.Equal<int?>(1, result.CardNumber);
        Assert.Single(deck.Cards);
    }
}
