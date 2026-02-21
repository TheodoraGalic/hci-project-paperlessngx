using HCI_2025_Project_Template.Themes;
using MaterialDesignColors;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace HCI_2025_Project_Template.ViewModels
{
    public class SettingsViewModel : INotifyPropertyChanged
    {
        private bool _isDarkTheme;
        private ThemeColor _selectedColor;
        public ObservableCollection<ThemeColor> AvailableColors { get; }

        public SettingsViewModel()
        {
            AvailableColors = new ObservableCollection<ThemeColor>
            {
                new ThemeColor { Name="DeepPurple", Color=Colors.DarkViolet },
                new ThemeColor { Name="Blue", Color=Colors.Blue },
                new ThemeColor { Name="Teal", Color=Colors.Teal },
                new ThemeColor { Name="Green", Color=Colors.Green },
                new ThemeColor { Name="Orange", Color=Colors.Orange },
                new ThemeColor { Name="Red", Color=Colors.Red }
            };

            _isDarkTheme = HCI_2025_Project_Template.Properties.Settings.Default.IsDarkTheme;
            string savedColorName = HCI_2025_Project_Template.Properties.Settings.Default.Color;
            //iz imena u tip Color
            var swatches = new SwatchesProvider().Swatches;
            var swatch = swatches.FirstOrDefault(s =>
                s.Name.Equals(savedColorName, StringComparison.OrdinalIgnoreCase));
            if (swatch != null)
            {
                var primaryColor = swatch.ExemplarHue.Color;
                ThemeService.ApplyTheme(_isDarkTheme, primaryColor);
            }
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

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
