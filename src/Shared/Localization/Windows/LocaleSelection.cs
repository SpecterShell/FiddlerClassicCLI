// Resolves application language from explicit preferences and the Windows user display language.
using System.Globalization;
using Windows.Win32;

namespace FiddlerClassicCLI.Localization;

internal static class LocaleSelection
{
    internal static string NormalizePreference(string preference)
    {
        if (string.Equals(preference, "system", StringComparison.OrdinalIgnoreCase)) return "system";
        if (string.Equals(preference, "en-US", StringComparison.OrdinalIgnoreCase)) return "en-US";
        if (string.Equals(preference, "zh-CN", StringComparison.OrdinalIgnoreCase)) return "zh-CN";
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
            if (current.Name is "zh-CN" or "zh-SG" or "zh-Hans") return "zh-CN";
        return "en-US";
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
