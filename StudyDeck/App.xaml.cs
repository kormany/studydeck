using StudyDeck.Model;
using StudyDeck.ViewModel;
using StudyDeck.Views;

namespace StudyDeck;

public partial class App : Application
{
    private readonly StudyDeckModel _model;
    private readonly DecksViewModel _decksViewModel;

    public App()
    {
        InitializeComponent();

        _model = new StudyDeckModel();
        _decksViewModel = new DecksViewModel(_model);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(
            new NavigationPage(
                new DecksPage(
                    _decksViewModel,
                    CreateDeckDetailsPage)));
    }

    private Page CreateDeckDetailsPage(Guid deckId)
    {
        DeckDetailsViewModel viewModel = new(_model, deckId);

        return new DeckDetailsPage(
            viewModel,
            CreateCardEditorPage);
    }

    private Page CreateCardEditorPage(Guid deckId, Guid? cardId)
    {
        CardEditorViewModel viewModel = new(
            _model, deckId, cardId);

        return new CardEditorPage(viewModel);
    }
}