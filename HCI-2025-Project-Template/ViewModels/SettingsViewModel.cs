using HCI_2025_Project_Template.Themes;
using HCI_2025_Project_Template.Services;
using System.Collections.ObjectModel;

namespace HCI_2025_Project_Template.ViewModels;

public class SettingsViewModel : BaseViewModel
{
    private bool _isDarkTheme = HCI_2025_Project_Template.Properties.Settings.Default.IsDarkTheme;
    private ThemeColor _selectedColor = ThemeService.FromColorNameToThemeColor(HCI_2025_Project_Template.Properties.Settings.Default.Color);
    public ObservableCollection<ThemeColor> AvailableColors { get; }

    private LanguageOption _selectedLanguage;
    public ObservableCollection<LanguageOption> AvailableLanguages { get; } = new(LocalizationService.AvailableLanguages);

    public LanguageOption SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (value == null || value == _selectedLanguage) return;
            _selectedLanguage = value;
            OnPropertyChanged();
            LocalizationService.SetLanguage(value.Code);
            Properties.Settings.Default.Language = value.Code;
            Properties.Settings.Default.Save();
        }
    }

    public SettingsViewModel()
    {
        AvailableColors = ThemeService.GetAvailableColors();
        _selectedLanguage = AvailableLanguages.First(l => l.Code == LocalizationService.CurrentLanguage);
        ThemeService.InitializeTheme();
    }

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            _isDarkTheme = value;
            OnPropertyChanged();
            Apply();
            Properties.Settings.Default.IsDarkTheme = IsDarkTheme;
            Properties.Settings.Default.Save();
        }
    }

    public ThemeColor SelectedColor
    {
        get => _selectedColor;
        set
        {
            _selectedColor = value;
            OnPropertyChanged();
            Apply();
            Properties.Settings.Default.Color = SelectedColor.Name;
            Properties.Settings.Default.Save();
        }
    }

    private void Apply()
    {
        //if (SelectedColor == null) return;

        ThemeService.ApplyTheme(IsDarkTheme, SelectedColor.Color);
    }
}
