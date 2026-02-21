using MaterialDesignThemes.Wpf;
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
}