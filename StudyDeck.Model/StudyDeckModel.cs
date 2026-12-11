using System.Diagnostics;
using StudyDeck.Persistence;
using StudyDeck.Persistence.Entities;

namespace StudyDeck.Model;

public partial class StudyDeckModel
{
    private readonly IStudyDeckPersistence _persistence;
    private readonly List<Deck> _decks;

    public IReadOnlyList<Deck> Decks => _decks;

    public event EventHandler? DecksChanged;

    public StudyDeckModel(IStudyDeckPersistence persistence)
    {
        _persistence = persistence;

        StudyDeckData data = _persistence.Load();

        ValidateLoadedData(data);
        ValidateLoadedPracticeSession(data);

        _decks = data.Decks;
        _activePracticeSession = data.ActivePracticeSession;
    }

    private bool TryCommitChange(
        Action rollback,
        bool decksChanged = true,
        bool practiceChanged = false)
    {
        try
        {
            _persistence.Save(new StudyDeckData
            {
                Decks = _decks,
                ActivePracticeSession = _activePracticeSession
            });
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
            rollback();

            return false;
        }

        if (decksChanged)
            DecksChanged?.Invoke(this, EventArgs.Empty);

        if (practiceChanged)
            OnPracticeChanged();

        return true;
    }
}