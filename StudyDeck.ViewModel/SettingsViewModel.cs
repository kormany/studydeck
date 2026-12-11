namespace StudyDeck.ViewModel;

public class SettingsViewModel : BindingSource
{
    private ThemeMode _selectedTheme;

    public ThemeMode[] Themes { get; } =
        Enum.GetValues<ThemeMode>();

    public string Version { get; }

    public ThemeMode SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (!Enum.IsDefined(value))
                return;

            if (SetProperty(ref _selectedTheme, value))
                ThemeChanged?.Invoke(this, value);
        }
    }

    public event EventHandler<ThemeMode>? ThemeChanged;

    public SettingsViewModel(
        ThemeMode selectedTheme,
        string version)
    {
        _selectedTheme = Enum.IsDefined(selectedTheme)
            ? selectedTheme
            : ThemeMode.System;

        Version = version;
    }
}