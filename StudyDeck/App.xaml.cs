using StudyDeck.Model;
using StudyDeck.Persistence;
using StudyDeck.Persistence.Entities;
using StudyDeck.Persistence.TextJSON;
using StudyDeck.ViewModel;
using StudyDeck.Views;

namespace StudyDeck;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(
    IActivationState? activationState)
    {
        try
        {
            string filePath = Path.Combine(
                FileSystem.AppDataDirectory,
                "studydeck.json");

            IStudyDeckPersistence persistence =
                new JsonStudyDeckPersistence(filePath);

            StudyDeckModel model = new(persistence);

            return new Window(
                new NavigationPage(CreateHomePage(model)));
        }
        catch (Exception exception) when (
            exception is IOException or
            UnauthorizedAccessException or
            InvalidDataException)
        {
            return new Window(CreateLoadingErrorPage());
        }
    }

    private Page CreateDeckDetailsPage(
    StudyDeckModel model,
    Guid deckId)
    {
        DeckDetailsViewModel viewModel = new(model, deckId);

        return new DeckDetailsPage(
            viewModel,
            (selectedDeckId, cardId) =>
                CreateCardEditorPage(
                    model, selectedDeckId, cardId),
            selectedDeckId =>
                CreateImportPage(model, selectedDeckId),
            () => CreatePracticePage(model));
    }

    private Page CreateCardEditorPage(
        StudyDeckModel model,
        Guid deckId,
        Guid? cardId)
    {
        CardEditorViewModel viewModel =
            new(model, deckId, cardId);

        return new CardEditorPage(viewModel);
    }

    private Page CreateLoadingErrorPage()
    {
        return new ContentPage
        {
            BackgroundColor = UserAppTheme == AppTheme.Dark
                ? Color.FromArgb("#0F172A")
                : Color.FromArgb("#F8FAFC"),

            Content = new VerticalStackLayout
            {
                Padding = 24,
                Spacing = 16,
                VerticalOptions = LayoutOptions.Center,

                Children =
                {
                    new Label
                    {
                        Text = "Unable to load StudyDeck",
                        FontSize = 24,
                        FontAttributes = FontAttributes.Bold,
                        HorizontalTextAlignment =
                            TextAlignment.Center
                    },

                    new Label
                    {
                        Text = "The application data could not be loaded. " +
                               "Your existing data has not been overwritten. " +
                               "Please restart the application.",
                        FontSize = 16,
                        HorizontalTextAlignment =
                            TextAlignment.Center
                    }
                }
            }
        };
    }

    private Page CreateImportPage(
        StudyDeckModel model,
        Guid? deckId = null)
    {
        ImportViewModel viewModel = new(
            model,
            new JsonDeckImportReader(),
            deckId);

        return new ImportPage(viewModel);
    }

    private Page CreatePracticePage(StudyDeckModel model)
    {
        PracticeViewModel viewModel = new(model);

        return new PracticePage(
            viewModel,
            session => CreateResultsPage(session));
    }

    private Page CreateResultsPage(PracticeSession session)
    {
        ResultsViewModel viewModel = new(session);

        return new ResultsPage(viewModel);
    }

    private Page CreateHomePage(StudyDeckModel model)
    {
        HomeViewModel viewModel = new(model);

        return new HomePage(
            viewModel,
            () => CreateDecksPage(model),
            deckId => CreateDeckDetailsPage(model, deckId),
            () => CreatePracticePage(model));
    }

    private Page CreateDecksPage(StudyDeckModel model)
    {
        DecksViewModel viewModel = new(model);

        return new DecksPage(
            viewModel,
            deckId => CreateDeckDetailsPage(model, deckId),
            () => CreateImportPage(model));
    }
}