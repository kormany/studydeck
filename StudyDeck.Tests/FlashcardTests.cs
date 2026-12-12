using StudyDeck.Model;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Tests;

public class FlashcardTests
{
    private readonly TestPersistence _persistence = new();
    private readonly StudyDeckModel _model;
    private readonly Deck _deck;

    public FlashcardTests()
    {
        _model = new StudyDeckModel(_persistence);
        Assert.Equal(DeckOperationResult.Success, _model.AddDeck("Biology"));
        _deck = Assert.Single(_model.Decks);
    }

    [Theory]
    [InlineData(" ", "Answer", CardOperationResult.EmptyQuestion)]
    [InlineData("Question", " ", CardOperationResult.EmptyAnswer)]
    public void EmptyCardContentIsRejected(string question, string answer, CardOperationResult expected)
    {
        Assert.Equal(expected, _model.AddCard(_deck.Id, question, answer));
        Assert.Empty(_deck.Cards);
    }

    [Fact]
    public void DuplicateCardIsRejectedAfterTrimming()
    {
        Assert.Equal(CardOperationResult.Success, _model.AddCard(_deck.Id, "Question", "Answer"));

        Assert.Equal(CardOperationResult.DuplicateCard, _model.AddCard(_deck.Id, " Question ", " Answer "));
        Assert.Single(_deck.Cards);
    }

    [Fact]
    public void FailedCardCreationLeavesDeckUnchanged()
    {
        DateTime updatedAt = _deck.UpdatedAt;
        _persistence.FailOnSave = true;

        Assert.Equal(CardOperationResult.PersistenceFailed, _model.AddCard(_deck.Id, "Question", "Answer"));
        Assert.Empty(_deck.Cards);
        Assert.Equal(updatedAt, _deck.UpdatedAt);
        Assert.Empty(Assert.Single(new StudyDeckModel(_persistence).Decks).Cards);
    }
}
