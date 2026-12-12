using StudyDeck.Model;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Tests;

public class DeckTests
{
    [Fact]
    public void AddDeckTrimsNameAndPersistsDeck()
    {
        var persistence = new TestPersistence();
        var model = new StudyDeckModel(persistence);

        Assert.Equal(DeckOperationResult.Success, model.AddDeck("  Biology  "));

        Deck deck = Assert.Single(new StudyDeckModel(persistence).Decks);
        Assert.Equal("Biology", deck.Name);
        Assert.False(deck.IsArchived);
    }

    [Fact]
    public void EmptyNameIsRejected()
    {
        var model = new StudyDeckModel(new TestPersistence());

        Assert.Equal(DeckOperationResult.EmptyName, model.AddDeck("  "));
        Assert.Empty(model.Decks);
    }

    [Fact]
    public void DuplicateNameIsRejectedRegardlessOfCase()
    {
        var model = new StudyDeckModel(new TestPersistence());
        Assert.Equal(DeckOperationResult.Success, model.AddDeck("Biology"));

        Assert.Equal(DeckOperationResult.DuplicateName, model.AddDeck(" biology "));
        Assert.Single(model.Decks);
    }

    [Fact]
    public void ArchiveAndRestoreArePersisted()
    {
        var persistence = new TestPersistence();
        var model = new StudyDeckModel(persistence);
        Assert.Equal(DeckOperationResult.Success, model.AddDeck("Biology"));
        Guid id = Assert.Single(model.Decks).Id;

        Assert.Equal(DeckOperationResult.Success, model.SetDeckArchived(id, true));
        model = new StudyDeckModel(persistence);
        Assert.True(Assert.Single(model.Decks).IsArchived);

        Assert.Equal(DeckOperationResult.Success, model.SetDeckArchived(id, false));
        Assert.False(Assert.Single(new StudyDeckModel(persistence).Decks).IsArchived);
    }

    [Fact]
    public void FailedRenameRestoresOriginalNameAndVersion()
    {
        var persistence = new TestPersistence();
        var model = new StudyDeckModel(persistence);
        Assert.Equal(DeckOperationResult.Success, model.AddDeck("Biology"));
        Deck deck = Assert.Single(model.Decks);
        DateTime updatedAt = deck.UpdatedAt;
        Guid version = model.DataVersion;
        persistence.FailOnSave = true;

        Assert.Equal(DeckOperationResult.PersistenceFailed, model.RenameDeck(deck.Id, "Chemistry"));
        Assert.Equal("Biology", deck.Name);
        Assert.Equal(updatedAt, deck.UpdatedAt);
        Assert.Equal(version, model.DataVersion);
        Assert.Equal("Biology", Assert.Single(new StudyDeckModel(persistence).Decks).Name);
    }
}
