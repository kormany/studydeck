using StudyDeck.Model;
using StudyDeck.Persistence.Entities;
using StudyDeck.Model.Practice;

namespace StudyDeck.ViewModel;

public class PracticeViewModel : BindingSource
{
    private readonly StudyDeckModel _model;

    private PracticeSession? _session;
    private Flashcard? _currentCard;

    private string _errorMessage = string.Empty;

    private bool _isActive;
    private bool _isProcessing;

    public bool HasSession => _session is not null;

    public string DeckName =>
    _session is { DeckId: null }
        ? _model.GetCurrentPracticeDeckName() ?? string.Empty
        : _session?.DeckName ?? string.Empty;

    public string ModeText => _session?.Mode switch
    {
        PracticeMode.DueCards when _session.DeckId is null =>
            "Daily review",

        PracticeMode.DueCards => "Due cards",

        PracticeMode.AllCards => "All cards",

        _ => string.Empty
    };

    public bool IsDuePractice =>
        _session?.Mode == PracticeMode.DueCards;

    public string Question =>
        _currentCard?.Question ?? string.Empty;

    public string Answer => IsAnswerRevealed
        ? _currentCard?.Answer ?? string.Empty
        : string.Empty;

    public bool IsAnswerRevealed =>
        _session?.IsAnswerRevealed ?? false;

    public bool IsRevealButtonVisible =>
        _currentCard is not null && !IsAnswerRevealed;

    public bool IsRatingVisible =>
        _currentCard is not null && IsAnswerRevealed;

    public int TotalCount =>
        _session?.CardIds.Count ?? 0;

    public int ReviewedCount =>
        _session?.Reviews.Count ?? 0;

    public int RemainingCount =>
        TotalCount - ReviewedCount;

    public int CurrentCardNumber =>
        Math.Min(ReviewedCount + 1, TotalCount);

    public double Progress => TotalCount == 0
        ? 0
        : (double)ReviewedCount / TotalCount;

    public string ProgressText =>
        $"{CurrentCardNumber} / {TotalCount}";

    public string AgainButtonText =>
        GetRatingButtonText(ReviewRating.Again);

    public string HardButtonText =>
        GetRatingButtonText(ReviewRating.Hard);

    public string GoodButtonText =>
        GetRatingButtonText(ReviewRating.Good);

    public string EasyButtonText =>
        GetRatingButtonText(ReviewRating.Easy);

    public string ErrorMessage => _errorMessage;

    public bool HasError =>
        !string.IsNullOrEmpty(ErrorMessage);

    public DelegateCommand RevealAnswerCommand { get; }

    public DelegateCommand AgainCommand { get; }

    public DelegateCommand HardCommand { get; }

    public DelegateCommand GoodCommand { get; }

    public DelegateCommand EasyCommand { get; }

    public event EventHandler<PracticeSession>? PracticeEnded;

    public PracticeViewModel(StudyDeckModel model)
    {
        _model = model;

        RevealAnswerCommand = new DelegateCommand(
            _ => RevealAnswer(),
            _ => CanRevealAnswer());

        AgainCommand = new DelegateCommand(
            _ => RateCard(ReviewRating.Again),
            _ => CanRateCard());

        HardCommand = new DelegateCommand(
            _ => RateCard(ReviewRating.Hard),
            _ => CanRateCard());

        GoodCommand = new DelegateCommand(
            _ => RateCard(ReviewRating.Good),
            _ => CanRateCard());

        EasyCommand = new DelegateCommand(
            _ => RateCard(ReviewRating.Easy),
            _ => CanRateCard());

        RefreshState();
    }

    public void Activate()
    {
        if (_isActive)
            return;

        _isActive = true;

        _model.PracticeChanged += OnPracticeChanged;

        RefreshState();
    }

    public void Deactivate()
    {
        if (!_isActive)
            return;

        _isActive = false;

        _model.PracticeChanged -= OnPracticeChanged;
    }

    public void EndPractice()
    {
        if (!HasSession || _isProcessing)
            return;

        PracticeSession? endedSession = null;

        bool success = ExecuteOperation(
            () => _model.EndPractice(out endedSession));

        if (success && endedSession is not null)
        {
            PracticeEnded?.Invoke(this, endedSession);
        }
    }

    private bool CanRevealAnswer()
    {
        return !_isProcessing &&
            HasSession &&
            IsRevealButtonVisible;
    }

    private bool CanRateCard()
    {
        return !_isProcessing &&
            HasSession &&
            IsRatingVisible;
    }

    private void RevealAnswer()
    {
        if (!CanRevealAnswer())
            return;

        ExecuteOperation(_model.RevealAnswer);
    }

    private void RateCard(ReviewRating rating)
    {
        if (!CanRateCard() || _currentCard is null)
            return;

        Guid cardId = _currentCard.Id;

        PracticeSession? endedSession = null;

        bool success = ExecuteOperation(
            () => _model.RateCurrentCard(
                cardId, rating, out endedSession));

        if (success && endedSession is not null)
        {
            PracticeEnded?.Invoke(this, endedSession);
        }
    }

    private bool ExecuteOperation(
        Func<PracticeOperationResult> operation)
    {
        if (_isProcessing)
            return false;

        _isProcessing = true;

        NotifyCommandsChanged();
        SetError(string.Empty);

        try
        {
            PracticeOperationResult result = operation();

            if (result != PracticeOperationResult.Success)
            {
                SetError(GetErrorMessage(result));

                return false;
            }

            return true;
        }
        finally
        {
            _isProcessing = false;

            RefreshState();
        }
    }

    private void OnPracticeChanged(object? sender, EventArgs e)
    {
        if (!_isProcessing)
            RefreshState();
    }

    private void RefreshState()
    {
        _session = _model.ActivePracticeSession;
        _currentCard = _model.GetCurrentPracticeCard();

        OnPropertyChanged(nameof(HasSession));
        OnPropertyChanged(nameof(DeckName));
        OnPropertyChanged(nameof(ModeText));
        OnPropertyChanged(nameof(IsDuePractice));

        OnPropertyChanged(nameof(Question));
        OnPropertyChanged(nameof(Answer));
        OnPropertyChanged(nameof(IsAnswerRevealed));
        OnPropertyChanged(nameof(IsRevealButtonVisible));
        OnPropertyChanged(nameof(IsRatingVisible));

        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(ReviewedCount));
        OnPropertyChanged(nameof(RemainingCount));
        OnPropertyChanged(nameof(CurrentCardNumber));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(ProgressText));

        OnPropertyChanged(nameof(AgainButtonText));
        OnPropertyChanged(nameof(HardButtonText));
        OnPropertyChanged(nameof(GoodButtonText));
        OnPropertyChanged(nameof(EasyButtonText));

        NotifyCommandsChanged();
    }

    private void NotifyCommandsChanged()
    {
        RevealAnswerCommand.OnCanExecuteChanged();

        AgainCommand.OnCanExecuteChanged();
        HardCommand.OnCanExecuteChanged();
        GoodCommand.OnCanExecuteChanged();
        EasyCommand.OnCanExecuteChanged();
    }

    private string GetRatingButtonText(ReviewRating rating)
    {
        TimeSpan? interval =
            _model.GetNextReviewInterval(rating);

        if (!interval.HasValue)
            return rating.ToString();

        return $"{rating}\n{FormatInterval(interval.Value)}";
    }

    private string FormatInterval(TimeSpan interval)
    {
        if (interval.TotalHours < 1)
            return $"{interval.TotalMinutes:0.#} min";

        if (interval.TotalDays < 1)
            return $"{interval.TotalHours:0.#} h";

        return $"{interval.TotalDays:0.#} d";
    }

    private void SetError(string message)
    {
        if (_errorMessage == message)
            return;

        _errorMessage = message;

        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(HasError));
    }

    private string GetErrorMessage(PracticeOperationResult result)
    {
        return result switch
        {
            PracticeOperationResult.NoActiveSession =>
                "There is no active practice session.",

            PracticeOperationResult.DeckNotFound =>
                "The selected deck no longer exists.",

            PracticeOperationResult.DeckArchived =>
                "Archived decks cannot be practiced.",

            PracticeOperationResult.NoCardsAvailable =>
                "There are no flashcards available for practice.",

            PracticeOperationResult.SessionAlreadyActive =>
                "Another practice session is already active.",

            PracticeOperationResult.CardNotFound =>
                "The current flashcard could not be found.",

            PracticeOperationResult.InvalidCard =>
                "The selected flashcard is invalid.",

            PracticeOperationResult.InvalidRating =>
                "The selected rating is invalid.",

            PracticeOperationResult.InvalidMode =>
                "The selected practice mode is invalid.",

            PracticeOperationResult.AnswerNotRevealed =>
                "Reveal the answer before rating the flashcard.",

            PracticeOperationResult.PersistenceFailed =>
                "The practice progress could not be saved.",

            _ => "An unexpected practice error occurred."
        };
    }
}