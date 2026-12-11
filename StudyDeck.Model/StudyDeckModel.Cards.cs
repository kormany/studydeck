using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model;

public partial class StudyDeckModel
{
    public Flashcard? FindCard(Guid deckId, Guid cardId)
    {
        return FindDeck(deckId)?.Cards
            .FirstOrDefault(card => card.Id == cardId);
    }

    public CardOperationResult AddCard(
        Guid deckId,
        string? question,
        string? answer)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return CardOperationResult.DeckNotFound;

        question = question?.Trim() ?? string.Empty;
        answer = answer?.Trim() ?? string.Empty;

        CardOperationResult result = ValidateCard(
            deck, question, answer);

        if (result != CardOperationResult.Success)
            return result;

        DateTime now = DateTime.UtcNow;
        DateTime previousUpdatedAt = deck.UpdatedAt;

        Flashcard card = CreateCard(question, answer, now);

        deck.Cards.Add(card);
        deck.UpdatedAt = now;

        if (!TryCommitChange(() =>
        {
            deck.Cards.Remove(card);
            deck.UpdatedAt = previousUpdatedAt;
        }))
        {
            return CardOperationResult.PersistenceFailed;
        }

        return CardOperationResult.Success;
    }

    public CardOperationResult UpdateCard(
        Guid deckId,
        Guid cardId,
        string? question,
        string? answer)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return CardOperationResult.DeckNotFound;

        Flashcard? card = deck.Cards
            .FirstOrDefault(card => card.Id == cardId);

        if (card is null)
            return CardOperationResult.CardNotFound;

        if (IsCardInActivePractice(deckId, cardId))
            return CardOperationResult.PracticeInProgress;

        question = question?.Trim() ?? string.Empty;
        answer = answer?.Trim() ?? string.Empty;

        CardOperationResult result = ValidateCard(
            deck, question, answer, cardId);

        if (result != CardOperationResult.Success)
            return result;

        if (card.Question == question && card.Answer == answer)
        {
            // Record the successful save without resetting the review schedule.
            return TryCommitChange(() => { }, decksChanged: false)
                ? CardOperationResult.Success
                : CardOperationResult.PersistenceFailed;
        }

        string previousQuestion = card.Question;
        string previousAnswer = card.Answer;
        DateTime previousCardUpdatedAt = card.UpdatedAt;
        DateTime previousDeckUpdatedAt = deck.UpdatedAt;
        DateTime previousNextReviewAt = card.NextReviewAt;
        TimeSpan previousReviewInterval = card.ReviewInterval;

        DateTime now = DateTime.UtcNow;

        card.Question = question;
        card.Answer = answer;
        card.UpdatedAt = now;
        card.NextReviewAt = now;
        card.ReviewInterval = TimeSpan.Zero;

        deck.UpdatedAt = now;

        if (!TryCommitChange(() =>
        {
            card.Question = previousQuestion;
            card.Answer = previousAnswer;
            card.UpdatedAt = previousCardUpdatedAt;
            card.NextReviewAt = previousNextReviewAt;
            card.ReviewInterval = previousReviewInterval;

            deck.UpdatedAt = previousDeckUpdatedAt;
        }))
        {
            return CardOperationResult.PersistenceFailed;
        }

        return CardOperationResult.Success;
    }

    public CardOperationResult DeleteCard(Guid deckId, Guid cardId)
    {
        Deck? deck = FindDeck(deckId);

        if (deck is null)
            return CardOperationResult.DeckNotFound;

        Flashcard? card = deck.Cards
            .FirstOrDefault(card => card.Id == cardId);

        if (card is null)
            return CardOperationResult.CardNotFound;

        if (IsCardInActivePractice(deckId, cardId))
            return CardOperationResult.PracticeInProgress;

        int index = deck.Cards.IndexOf(card);
        DateTime previousUpdatedAt = deck.UpdatedAt;

        deck.Cards.RemoveAt(index);
        deck.UpdatedAt = DateTime.UtcNow;

        if (!TryCommitChange(() =>
        {
            deck.Cards.Insert(index, card);
            deck.UpdatedAt = previousUpdatedAt;
        }))
        {
            return CardOperationResult.PersistenceFailed;
        }

        return CardOperationResult.Success;
    }

    private static CardOperationResult ValidateCard(
        Deck deck,
        string question,
        string answer,
        Guid? excludedCardId = null)
    {
        CardOperationResult result = ValidateCardContent(
            question, answer);

        if (result != CardOperationResult.Success)
            return result;

        bool isDuplicate = deck.Cards.Any(card =>
            card.Id != excludedCardId &&
            card.Question == question &&
            card.Answer == answer);

        if (isDuplicate)
            return CardOperationResult.DuplicateCard;

        return CardOperationResult.Success;
    }

    private static CardOperationResult ValidateCardContent(
        string? question,
        string? answer)
    {
        if (string.IsNullOrWhiteSpace(question))
            return CardOperationResult.EmptyQuestion;

        if (string.IsNullOrWhiteSpace(answer))
            return CardOperationResult.EmptyAnswer;

        return CardOperationResult.Success;
    }

    private static Flashcard CreateCard(
        string question,
        string answer,
        DateTime now)
    {
        return new Flashcard
        {
            Question = question,
            Answer = answer,
            CreatedAt = now,
            UpdatedAt = now,
            NextReviewAt = now,
            ReviewInterval = TimeSpan.Zero
        };
    }
}