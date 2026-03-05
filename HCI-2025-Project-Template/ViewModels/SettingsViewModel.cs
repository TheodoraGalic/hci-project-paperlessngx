using HCI_2025_Project_Template.Themes;
using System.Collections.ObjectModel;

namespace HCI_2025_Project_Template.ViewModels;

    public class SettingsViewModel : BaseViewModel
    {
        private bool _isDarkTheme;
        private ThemeColor _selectedColor;
        public ObservableCollection<ThemeColor> AvailableColors { get; }

        public SettingsViewModel()
        {
            AvailableColors = ThemeService.GetAvailableColors();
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
            if (SelectedColor == null) return;

            ThemeService.ApplyTheme(IsDarkTheme, SelectedColor.Color);
        }
        /*
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        */
    }
