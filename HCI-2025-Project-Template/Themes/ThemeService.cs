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

        var primaryColor = FromColorNameToThemeColor(savedColorName);
        ThemeService.ApplyTheme(isDarkTheme, primaryColor.Color);
    }

    public static ThemeColor FromColorNameToThemeColor(string colorName)
    {
        var swatches = new SwatchesProvider().Swatches;
        var swatch = swatches.FirstOrDefault(s =>
            s.Name.Equals(colorName, StringComparison.OrdinalIgnoreCase));

        // Ako ime nije pronađeno (prvo pokretanje, prazna ili neispravna vrijednost), koristi plavu
        if (swatch == null)
        {
            Console.WriteLine($"Upozorenje: boja '{colorName}' nije pronađena, koristim Blue.");
            return new ThemeColor("Blue", Colors.Blue);
        }

        return new ThemeColor(swatch.Name, swatch.ExemplarHue.Color);
    }

    public static ObservableCollection<ThemeColor> GetAvailableColors()
    {
        return new ObservableCollection<ThemeColor>
            {
                new ThemeColor ("DeepPurple",Colors.DarkViolet),
                new ThemeColor ("Blue", Colors.Blue),
                new ThemeColor ("Teal", Colors.Teal),
                new ThemeColor ("Green", Colors.Green),
                new ThemeColor ("Orange", Colors.Orange ),
                new ThemeColor ("Red", Colors.Red )
            };
    }
}