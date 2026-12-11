using StudyDeck.Model;
using StudyDeck.Model.Practice;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.ViewModel;

public class PracticeViewModel : BindingSource
{
    private readonly StudyDeckModel _model;

    private PracticeSession? _session;
    private Deck? _currentDeck;
    private Flashcard? _currentCard;

    private string _errorMessage = string.Empty;

    private bool _isActive;
    private bool _isProcessing;

    public bool HasSession => _session is not null;

    public string DeckName =>
        _currentDeck?.Name ?? string.Empty;

    public string ModeText => _session?.Mode switch
    {
        PracticeMode.DueCards when _session.DeckId is null =>
            "Daily review",

        PracticeMode.DueCards => "Due cards",

        PracticeMode.AllCards => "Free practice",

        _ => string.Empty
    };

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

    public double Progress => TotalCount == 0
        ? 0
        : (double)CurrentCardNumber / TotalCount;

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

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError =>
        !string.IsNullOrEmpty(ErrorMessage);

    public DelegateCommand RevealAnswerCommand { get; }

    public DelegateCommand RateCommand { get; }

    private int CurrentCardNumber =>
        Math.Min(ReviewedCount + 1, TotalCount);

    public event EventHandler<PracticeSession>? PracticeEnded;

    public PracticeViewModel(StudyDeckModel model)
    {
        _model = model;

        RevealAnswerCommand = new DelegateCommand(
            _ => RevealAnswer(),
            _ => CanRevealAnswer());

        RateCommand = new DelegateCommand(
            parameter =>
            {
                if (parameter is ReviewRating rating)
                    RateCard(rating);
            },
            parameter =>
                parameter is ReviewRating rating &&
                Enum.IsDefined(rating) &&
                CanRateCard());

        Refresh();
    }

    public void Activate()
    {
        if (_isActive)
            return;

        _isActive = true;
        _model.PracticeChanged += OnPracticeChanged;

        Refresh();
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
            PracticeEnded?.Invoke(this, endedSession);
    }

    public void Refresh()
    {
        _session = _model.ActivePracticeSession;

        (_currentDeck, _currentCard) =
            _model.GetCurrentPracticeEntry();

        OnPropertyChanged(string.Empty);
        NotifyCommandsChanged();
    }

    private void RevealAnswer()
    {
        if (CanRevealAnswer())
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
            PracticeEnded?.Invoke(this, endedSession);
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

    private bool ExecuteOperation(
        Func<PracticeOperationResult> operation)
    {
        if (_isProcessing)
            return false;

        _isProcessing = true;

        NotifyCommandsChanged();
        ErrorMessage = string.Empty;

        try
        {
            PracticeOperationResult result = operation();

            if (result == PracticeOperationResult.Success)
                return true;

            ErrorMessage = OperationMessages.GetMessage(result);

            return false;
        }
        finally
        {
            _isProcessing = false;
            Refresh();
        }
    }

    private void OnPracticeChanged(object? sender, EventArgs e)
    {
        if (!_isProcessing)
            Refresh();
    }

    private void NotifyCommandsChanged()
    {
        RevealAnswerCommand.OnCanExecuteChanged();
        RateCommand.OnCanExecuteChanged();
    }

    private string GetRatingButtonText(ReviewRating rating)
    {
        if (_session?.Mode != PracticeMode.DueCards ||
            _currentCard is null)
        {
            return rating.ToString();
        }

        TimeSpan interval =
            SpacedRepetitionScheduler.CalculateNextInterval(
                _currentCard.ReviewInterval, rating);

        return $"{rating}\n{FormatInterval(interval)}";
    }

    private static string FormatInterval(TimeSpan interval)
    {
        if (interval.TotalHours < 1)
            return $"{interval.TotalMinutes:0.#} min";

        if (interval.TotalDays < 1)
            return $"{interval.TotalHours:0.#} h";

        return $"{interval.TotalDays:0.#} d";
    }
}