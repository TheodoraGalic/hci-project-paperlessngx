using MaterialDesignColors;
using MaterialDesignThemes.Wpf;
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace HCI_2025_Project_Template.Themes;

public static class ThemeService
{
    private static readonly PaletteHelper _paletteHelper = new PaletteHelper();

    public static void ApplyTheme(bool isDark, Color primaryColor)
    {
        var theme = _paletteHelper.GetTheme();

        theme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);
        theme.SetPrimaryColor(primaryColor);

        _paletteHelper.SetTheme(theme);
    }

    public static void InitializeTheme()
    {
        var isDarkTheme = HCI_2025_Project_Template.Properties.Settings.Default.IsDarkTheme;
        string savedColorName = HCI_2025_Project_Template.Properties.Settings.Default.Color;
        //iz imena u tip Color
        var swatches = new SwatchesProvider().Swatches;
        var swatch = swatches.FirstOrDefault(s =>
            s.Name.Equals(savedColorName, StringComparison.OrdinalIgnoreCase));
        if (swatch != null)
        {
            var primaryColor = swatch.ExemplarHue.Color;
            ThemeService.ApplyTheme(isDarkTheme, primaryColor);
        }
    }

    public static ObservableCollection<ThemeColor> GetAvailableColors()
    {
        return new ObservableCollection<ThemeColor>
            {
                new ThemeColor { Name="DeepPurple", Color=Colors.DarkViolet },
                new ThemeColor { Name="Blue", Color=Colors.Blue },
                new ThemeColor { Name="Teal", Color=Colors.Teal },
                new ThemeColor { Name="Green", Color=Colors.Green },
                new ThemeColor { Name="Orange", Color=Colors.Orange },
                new ThemeColor { Name="Red", Color=Colors.Red }
            };
    }
}