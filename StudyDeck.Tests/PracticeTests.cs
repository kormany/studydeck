using StudyDeck.Model;
using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Tests;

public class PracticeTests
{
    private readonly TestPersistence _persistence = new();
    private readonly StudyDeckModel _model;
    private readonly Deck _deck;
    private readonly Flashcard _card;

    public PracticeTests()
    {
        _model = new StudyDeckModel(_persistence);
        Assert.Equal(DeckOperationResult.Success, _model.AddDeck("Biology"));
        _deck = Assert.Single(_model.Decks);
        Assert.Equal(CardOperationResult.Success, _model.AddCard(_deck.Id, "Question", "Answer"));
        _card = Assert.Single(_deck.Cards);
    }

    [Fact]
    public void OnlyOnePracticeSessionCanBeActive()
    {
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.DueCards));
        Guid id = _model.ActivePracticeSession!.Id;

        Assert.Equal(PracticeOperationResult.SessionAlreadyActive, _model.StartAllDuePractice());
        Assert.Equal(id, _model.ActivePracticeSession!.Id);
    }

    [Fact]
    public void DueReviewUpdatesScheduleAndFreePracticePreservesIt()
    {
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.DueCards));
        Assert.Equal(PracticeOperationResult.Success, _model.RevealAnswer());
        DateTime before = DateTime.UtcNow;

        Assert.Equal(PracticeOperationResult.Success,
            _model.RateCurrentCard(_card.Id, ReviewRating.Again, out PracticeSession? completed));
        DateTime after = DateTime.UtcNow;
        Assert.NotNull(completed);
        Assert.Equal(TimeSpan.FromMinutes(10), _card.ReviewInterval);
        Assert.InRange(_card.NextReviewAt, before.AddMinutes(10), after.AddMinutes(10));
        DateTime scheduledAt = _card.NextReviewAt;
        TimeSpan interval = _card.ReviewInterval;
        Assert.Equal(PracticeOperationResult.NoCardsAvailable, _model.StartPractice(_deck.Id, PracticeMode.DueCards));

        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.AllCards));
        Assert.Equal(PracticeOperationResult.Success, _model.RevealAnswer());
        Assert.Equal(PracticeOperationResult.Success,
            _model.RateCurrentCard(_card.Id, ReviewRating.Easy, out PracticeSession? freeSession));

        Assert.NotNull(freeSession);
        Assert.Equal(ReviewRating.Easy, Assert.Single(freeSession.Reviews).Rating);
        Assert.Equal(scheduledAt, _card.NextReviewAt);
        Assert.Equal(interval, _card.ReviewInterval);
    }

    [Fact]
    public void CardCannotBeRatedBeforeAnswerIsRevealed()
    {
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.AllCards));

        Assert.Equal(PracticeOperationResult.AnswerNotRevealed,
            _model.RateCurrentCard(_card.Id, ReviewRating.Good, out _));
        Assert.Empty(_model.ActivePracticeSession!.Reviews);
    }

    [Fact]
    public void CardCannotBeRatedTwiceInSameSession()
    {
        Assert.Equal(CardOperationResult.Success, _model.AddCard(_deck.Id, "Second question", "Second answer"));
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.AllCards));
        Flashcard first = _model.GetCurrentPracticeEntry().Card!;
        Assert.Equal(PracticeOperationResult.Success, _model.RevealAnswer());
        Assert.Equal(PracticeOperationResult.Success,
            _model.RateCurrentCard(first.Id, ReviewRating.Good, out PracticeSession? ended));
        Assert.Null(ended);
        Assert.Equal(PracticeOperationResult.Success, _model.RevealAnswer());

        Assert.Equal(PracticeOperationResult.InvalidCard,
            _model.RateCurrentCard(first.Id, ReviewRating.Easy, out _));
        Assert.Single(_model.ActivePracticeSession!.Reviews);
    }

    [Fact]
    public void ActivePracticeProtectsDeckAndCardFromDeletion()
    {
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.AllCards));

        Assert.Equal(DeckOperationResult.PracticeInProgress, _model.DeleteDeck(_deck.Id));
        Assert.Equal(DeckOperationResult.PracticeInProgress, _model.SetDeckArchived(_deck.Id, true));
        Assert.Equal(CardOperationResult.PracticeInProgress, _model.DeleteCard(_deck.Id, _card.Id));
        Assert.Equal(CardOperationResult.PracticeInProgress,
            _model.UpdateCard(_deck.Id, _card.Id, "Changed question", "Answer"));
    }

    [Fact]
    public void UnfinishedPracticeRestoresRevealedAnswer()
    {
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.AllCards));
        Guid sessionId = _model.ActivePracticeSession!.Id;
        Assert.Equal(PracticeOperationResult.Success, _model.RevealAnswer());

        var restored = new StudyDeckModel(_persistence);

        Assert.NotNull(restored.ActivePracticeSession);
        Assert.Equal(sessionId, restored.ActivePracticeSession.Id);
        Assert.True(restored.ActivePracticeSession.IsAnswerRevealed);
        Assert.Equal(_card.Id, restored.GetCurrentPracticeEntry().Card!.Id);
    }

    [Fact]
    public void FailedFinalRatingRollsBackScheduleAndSession()
    {
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.DueCards));
        Assert.Equal(PracticeOperationResult.Success, _model.RevealAnswer());
        DateTime scheduledAt = _card.NextReviewAt;
        TimeSpan interval = _card.ReviewInterval;
        Guid version = _model.DataVersion;
        _persistence.FailOnSave = true;

        Assert.Equal(PracticeOperationResult.PersistenceFailed,
            _model.RateCurrentCard(_card.Id, ReviewRating.Good, out PracticeSession? ended));

        Assert.Null(ended);
        Assert.Null(_model.PendingResultsSession);
        Assert.NotNull(_model.ActivePracticeSession);
        Assert.False(_model.ActivePracticeSession.IsEnded);
        Assert.True(_model.ActivePracticeSession.IsAnswerRevealed);
        Assert.Empty(_model.ActivePracticeSession.Reviews);
        Assert.Equal(scheduledAt, _card.NextReviewAt);
        Assert.Equal(interval, _card.ReviewInterval);
        Assert.Null(_deck.LastPracticedAt);
        Assert.Equal(version, _model.DataVersion);
        Assert.NotNull(new StudyDeckModel(_persistence).ActivePracticeSession);
    }

    [Fact]
    public void InvalidSavedSessionIsDiscardedWithoutLosingDecks()
    {
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.AllCards));
        StudyDeckData data = _persistence.Load();
        data.ActivePracticeSession!.CardIds.Clear();
        _persistence.Save(data);

        var restored = new StudyDeckModel(_persistence);

        Assert.True(restored.WasPracticeSessionDiscarded);
        Assert.False(restored.HasActivePractice);
        Assert.Equal(_card.Id, Assert.Single(Assert.Single(restored.Decks).Cards).Id);
        Assert.Null(_persistence.Load().ActivePracticeSession);
    }

    [Fact]
    public void CompletedSessionResultsCanBeRestored()
    {
        Assert.Equal(PracticeOperationResult.Success, _model.StartPractice(_deck.Id, PracticeMode.DueCards));
        Assert.Equal(PracticeOperationResult.Success, _model.RevealAnswer());
        Assert.Equal(PracticeOperationResult.Success,
            _model.RateCurrentCard(_card.Id, ReviewRating.Good, out PracticeSession? ended));
        Assert.NotNull(ended);

        var restored = new StudyDeckModel(_persistence);
        Assert.False(restored.HasActivePractice);
        Assert.NotNull(restored.PendingResultsSession);
        Assert.Equal(ended.Id, restored.PendingResultsSession.Id);
        var statistics = new PracticeStatistics(restored.PendingResultsSession);
        Assert.True(statistics.IsCompleted);
        Assert.Equal(1, statistics.GoodCount);
        Assert.Equal(1.0, statistics.RecallRate);

        restored.ClearPendingResults();
        Assert.Null(new StudyDeckModel(_persistence).PendingResultsSession);
    }
}
