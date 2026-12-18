using System.Windows;

namespace HCI_2025_Project_Template.Services;

public record LanguageOption(string Code, string Name);

public static class LocalizationService
{
    public const string DefaultLanguage = "sr";

    public static IReadOnlyList<LanguageOption> AvailableLanguages { get; } = new List<LanguageOption>
    {
        new("sr", "Srpski"),
        new("en", "English")
    };

    public static string CurrentLanguage { get; private set; } = DefaultLanguage;

    /// <summary>
    /// Javlja se nakon promjene jezika, da prozor može osvježiti tekstove koji se ne vežu preko DynamicResource.
    /// </summary>
    public static event EventHandler LanguageChanged;

    private static ResourceDictionary _currentDictionary;

    /// <summary>
    /// Učitava jezik sačuvan u Podešavanjima. Poziva se pri pokretanju, prije otvaranja prozora.
    /// </summary>
    public static void Initialize()
    {
        var saved = HCI_2025_Project_Template.Properties.Settings.Default.Language;
        SetLanguage(string.IsNullOrWhiteSpace(saved) ? DefaultLanguage : saved);
    }

    /// <summary>
    /// Mijenja rječnik sa tekstovima. Svi DynamicResource vezani za tekst se odmah osvježavaju.
    /// </summary>
    public static void SetLanguage(string code)
    {
        if (!AvailableLanguages.Any(l => l.Code == code))
            code = DefaultLanguage;

        var dictionaries = Application.Current.Resources.MergedDictionaries;

        if (_currentDictionary != null)
            dictionaries.Remove(_currentDictionary);

        _currentDictionary = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Resources/Strings.{code}.xaml", UriKind.Absolute)
        };
        dictionaries.Add(_currentDictionary);
        CurrentLanguage = code;
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Vraća tekst za ključ u trenutnom jeziku. Ako ključ ne postoji, vraća sam ključ.
    /// </summary>
    public static string Get(string key)
    {
        return Application.Current.TryFindResource(key) as string ?? key;
    }
}
