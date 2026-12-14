// Reads string-only catalogs embedded in each assembly without loading satellite DLLs.
using System.Collections.Concurrent;
using System.Globalization;
using System.Resources;

namespace FiddlerClassicCLI.Localization;

internal sealed class LocaleCatalog
{
    internal const string DefaultLocale = "en";

    internal static readonly string[] SupportedLocales =
    {
        "en", "zh-Hans", "zh-Hant", "ja", "ko", "de", "fr", "es", "pt-BR", "ru", "it", "pl", "tr", "cs"
    };

    private static readonly ConcurrentDictionary<string, ResourceManager> Managers = new();
    private static readonly HashSet<string> Catalogs = new HashSet<string>(typeof(LocaleCatalog).Assembly
        .GetManifestResourceNames().Where(name => name.StartsWith("FiddlerClassicCLI.Localization.", StringComparison.Ordinal)
            && name.EndsWith(".resources", StringComparison.Ordinal))
        .Select(name => name.Substring(0, name.Length - ".resources".Length)), StringComparer.Ordinal);

    internal LocaleCatalog(string locale)
    {
        Locale = NormalizeOrDefault(locale);
    }

    internal string Locale { get; }

    internal static string? TryNormalizeSupportedLocale(string? locale)
    {
        if (string.IsNullOrEmpty(locale)) return null;
        foreach (var supported in SupportedLocales)
            if (string.Equals(locale, supported, StringComparison.OrdinalIgnoreCase)) return supported;
        return null;
    }

    internal static string NormalizeOrDefault(string? locale) => TryNormalizeSupportedLocale(locale) ?? DefaultLocale;

    /// <summary>Returns a specific culture suitable for string.Format on both .NET Framework 4.8 and .NET 10.</summary>
    internal static CultureInfo GetFormattingCulture(string locale) => NormalizeOrDefault(locale) switch
    {
        "zh-Hans" => CultureInfo.GetCultureInfo("zh-CN"),
        "zh-Hant" => CultureInfo.GetCultureInfo("zh-TW"),
        "ja" => CultureInfo.GetCultureInfo("ja-JP"),
        "ko" => CultureInfo.GetCultureInfo("ko-KR"),
        "de" => CultureInfo.GetCultureInfo("de-DE"),
        "fr" => CultureInfo.GetCultureInfo("fr-FR"),
        "es" => CultureInfo.GetCultureInfo("es-ES"),
        "pt-BR" => CultureInfo.GetCultureInfo("pt-BR"),
        "ru" => CultureInfo.GetCultureInfo("ru-RU"),
        "it" => CultureInfo.GetCultureInfo("it-IT"),
        "pl" => CultureInfo.GetCultureInfo("pl-PL"),
        "tr" => CultureInfo.GetCultureInfo("tr-TR"),
        "cs" => CultureInfo.GetCultureInfo("cs-CZ"),
        _ => CultureInfo.GetCultureInfo("en-US")
    };

    /// <summary>Formats a complete template, falling back to the English catalog for missing translations.</summary>
    /// <param name="key">The catalog prefix followed by the stable resource name.</param>
    /// <param name="args">Values inserted without modifying any captured evidence.</param>
    internal string Get(string key, params object?[] args)
    {
        var value = Lookup(key, Locale) ?? Lookup(key, DefaultLocale)
            ?? throw new MissingManifestResourceException(key);
        return args.Length == 0 ? value : string.Format(GetFormattingCulture(Locale), value, args);
    }

    internal string FormatError(Exception error) => ResourceErrors.Localize(error, Locale);

    internal static string? Lookup(string key, string locale)
    {
        var separator = key.IndexOf('.');
        if (separator < 1 || separator == key.Length - 1) return null;
        var name = "FiddlerClassicCLI.Localization." + locale + "." + key.Substring(0, separator);
        // Peer-supplied unknown keys must not grow the process-wide ResourceManager cache.
        if (!Catalogs.Contains(name)) return null;
        var manager = Managers.GetOrAdd(name, resourceName => new ResourceManager(resourceName, typeof(LocaleCatalog).Assembly));
        try { return manager.GetString(key, CultureInfo.InvariantCulture); }
        catch (MissingManifestResourceException) { return null; }
    }
}

internal static class ResourceText
{
    private static readonly AsyncLocal<string?> SelectedLocale = new();

    // This context belongs to CLI presentation, never to Fiddler's thread or global cultures.
    internal static string Locale
    {
        get => SelectedLocale.Value ?? LocaleCatalog.DefaultLocale;
        set => SelectedLocale.Value = LocaleCatalog.NormalizeOrDefault(value);
    }

    internal static string English(string key, params object?[] args) => new LocaleCatalog(LocaleCatalog.DefaultLocale).Get(key, args);
    internal static string Current(string key, params object?[] args) => new LocaleCatalog(Locale).Get(key, args);
    internal static bool HasKey(string key) => LocaleCatalog.Lookup(key, LocaleCatalog.DefaultLocale) is not null;
}
