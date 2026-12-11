namespace StudyDeck.ViewModel;

public class SettingsViewModel : BindingSource
{
    private int _selectedThemeIndex;

    public string[] Themes { get; } =
        ["System", "Light", "Dark"];

    public string Version { get; }

    public int SelectedThemeIndex
    {
        get => _selectedThemeIndex;
        set
        {
            if (value < 0 || value >= Themes.Length ||
                _selectedThemeIndex == value)
                return;

            _selectedThemeIndex = value;

            OnPropertyChanged();

            ThemeChanged?.Invoke(this, value);
        }
    }

    public event EventHandler<int>? ThemeChanged;

    public SettingsViewModel(int selectedThemeIndex, string version)
    {
        _selectedThemeIndex = selectedThemeIndex >= 0 &&
                              selectedThemeIndex < Themes.Length
            ? selectedThemeIndex
            : 0;

        Version = version;
    }
}