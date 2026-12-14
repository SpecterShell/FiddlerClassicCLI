// Resolves application language from explicit preferences and the Windows user display language.
using System.Globalization;
using Windows.Win32;

namespace FiddlerClassicCLI.Localization;

internal static class LocaleSelection
{
    internal static string NormalizePreference(string preference)
    {
        if (string.Equals(preference, "system", StringComparison.OrdinalIgnoreCase)) return "system";
        if (LocaleCatalog.TryNormalizeSupportedLocale(preference) is string supported) return supported;
        throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("Locale.InvalidPreference")), "Locale.InvalidPreference");
    }

    /// <summary>Resolves invocation, saved, and Windows preferences without changing any thread culture.</summary>
    /// <param name="invocationOverride">Optional per-run preference, including system.</param>
    /// <param name="savedPreference">The current user's saved preference, or null for system.</param>
    /// <param name="systemCulture">Optional Windows UI culture supplied by isolated tests.</param>
    internal static string Resolve(string? invocationOverride = null, string? savedPreference = null, CultureInfo? systemCulture = null)
    {
        var preference = NormalizePreference(invocationOverride ?? savedPreference ?? "system");
        if (preference != "system") return preference;
        var culture = systemCulture ?? SystemCulture();
        for (var current = culture; current.Name.Length != 0; current = current.Parent)
        {
            var matched = current.Name switch
            {
                "zh-CN" or "zh-SG" or "zh-Hans" => "zh-Hans",
                "zh-TW" or "zh-HK" or "zh-MO" or "zh-Hant" => "zh-Hant",
                "ja" => "ja",
                "ko" => "ko",
                "de" => "de",
                "fr" => "fr",
                "es" => "es",
                "pt" => "pt-BR",
                "ru" => "ru",
                "it" => "it",
                "pl" => "pl",
                "tr" => "tr",
                "cs" => "cs",
                _ => null
            };
            if (matched is not null) return matched;
        }
        return LocaleCatalog.DefaultLocale;
    }

    internal static CultureInfo SystemCulture()
    {
#if !NETFRAMEWORK
        if (!OperatingSystem.IsWindowsVersionAtLeast(5, 0)) return CultureInfo.CurrentUICulture;
#endif
        try { return CultureInfo.GetCultureInfo(PInvoke.GetUserDefaultUILanguage()); }
        catch (CultureNotFoundException) { return CultureInfo.CurrentUICulture; }
        catch (DllNotFoundException) { return CultureInfo.CurrentUICulture; }
    }
}
