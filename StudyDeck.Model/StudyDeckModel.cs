using System.Diagnostics;
using StudyDeck.Persistence;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model;

public partial class StudyDeckModel
{
    private readonly IStudyDeckPersistence _persistence;
    private readonly List<Deck> _decks;

    public IReadOnlyList<Deck> Decks => _decks;

    public bool WasPracticeSessionDiscarded { get; }

    public Guid DataVersion { get; private set; }

    public PracticeSession? PendingResultsSession { get; private set; }

    public event EventHandler? DecksChanged;

    public StudyDeckModel(IStudyDeckPersistence persistence)
    {
        _persistence = persistence;

        StudyDeckData data = _persistence.Load();

        ValidateLoadedData(data);

        _decks = data.Decks;
        DataVersion = data.DataVersion;
        PendingResultsSession = data.PendingResultsSession;

        try
        {
            ValidateLoadedPracticeSession(data);
            _activePracticeSession = data.ActivePracticeSession;
        }
        catch (InvalidDataException exception)
        {
            Debug.WriteLine(exception);
            WasPracticeSessionDiscarded = true;
            data.ActivePracticeSession = null;

            try
            {
                _persistence.Save(data);
            }
            catch (Exception saveException) when (
                saveException is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine(saveException);
            }
        }

        if (_activePracticeSession?.DeckId is Guid deckId &&
            FindDeck(deckId) is Deck deck)
        {
            _activePracticeSession.DeckName = deck.Name;
        }
    }

    public void ClearPendingResults()
    {
        if (PendingResultsSession is not PracticeSession session)
            return;

        PendingResultsSession = null;

        if (!TrySaveData(DataVersion))
            PendingResultsSession = session;
    }

    private bool TryCommitChange(
        Action rollback,
        bool decksChanged = true,
        bool practiceChanged = false)
    {
        Guid version = Guid.NewGuid();

        if (!TrySaveData(version))
        {
            rollback();
            return false;
        }

        DataVersion = version;

        if (decksChanged)
            DecksChanged?.Invoke(this, EventArgs.Empty);

        if (practiceChanged)
            OnPracticeChanged();

        return true;
    }

    private bool TrySaveData(Guid version)
    {
        try
        {
            _persistence.Save(new StudyDeckData
            {
                Decks = _decks,
                ActivePracticeSession = _activePracticeSession,
                DataVersion = version,
                PendingResultsSession = PendingResultsSession
            });

            return true;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
            return false;
        }
    }
}
