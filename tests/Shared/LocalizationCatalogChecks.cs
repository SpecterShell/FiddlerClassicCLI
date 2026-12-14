// Exercises compiled resource catalogs and shared locale storage on both runtime targets.
using System.Collections;
using System.Globalization;
using System.Resources;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Localization.Tests;

public sealed class LocalizationCatalogChecks
{
    [Theory]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("zh-SG", "zh-Hans")]
    [InlineData("zh-Hans", "zh-Hans")]
    [InlineData("zh-Hans-MY", "zh-Hans")]
    [InlineData("zh-TW", "zh-Hant")]
    [InlineData("zh-HK", "zh-Hant")]
    [InlineData("zh-MO", "zh-Hant")]
    [InlineData("zh-Hant", "zh-Hant")]
    [InlineData("ja-JP", "ja")]
    [InlineData("ko-KR", "ko")]
    [InlineData("de-DE", "de")]
    [InlineData("de-AT", "de")]
    [InlineData("fr-FR", "fr")]
    [InlineData("fr-CA", "fr")]
    [InlineData("es-ES", "es")]
    [InlineData("es-MX", "es")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("ru-RU", "ru")]
    [InlineData("it-IT", "it")]
    [InlineData("pl-PL", "pl")]
    [InlineData("tr-TR", "tr")]
    [InlineData("cs-CZ", "cs")]
    [InlineData("en-GB", "en")]
    [InlineData("nl-NL", "en")]
    public void ResolvesSupportedDisplayCultures(string culture, string expected)
    {
        Assert.Equal(expected, LocaleSelection.Resolve(systemCulture: CultureInfo.GetCultureInfo(culture)));
    }

    [Fact]
    public void OverrideThenPreferenceThenDisplayLanguageDetermineLocale()
    {
        var chinese = CultureInfo.GetCultureInfo("zh-CN");
        var english = CultureInfo.GetCultureInfo("en-US");
        Assert.Equal("en", LocaleSelection.Resolve("en", "zh-Hans", chinese));
        Assert.Equal("zh-Hans", LocaleSelection.Resolve(null, "zh-Hans", english));
        Assert.Equal("zh-Hans", LocaleSelection.Resolve("system", "en", chinese));
        Assert.Equal("zh-Hans", LocaleSelection.Resolve(null, "system", chinese));
        Assert.Equal("en", LocaleSelection.NormalizePreference("EN"));
        Assert.Equal("zh-Hans", LocaleSelection.NormalizePreference("ZH-hans"));
        Assert.Equal("pt-BR", LocaleSelection.NormalizePreference("PT-br"));
        var error = Assert.Throws<ArgumentException>(() => LocaleSelection.NormalizePreference("nl-NL"));
        Assert.Equal("Locale must be system, en, zh-Hans, zh-Hant, ja, ko, de, fr, es, pt-BR, ru, it, pl, tr, or cs.", error.Message);
        Assert.Contains("语言", new LocaleCatalog("zh-Hans").FormatError(error));
    }

    [Fact]
    public void CatalogLookupAndErrorPresentationLeaveThreadCulturesAndEnglishMessagesIntact()
    {
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        var error = ResourceErrors.Attach(new InvalidDataException(ResourceText.English("Validation.HeaderName", "X-Test")),
            "Validation.HeaderName", "X-Test");
        Assert.Equal("Header name 'X-Test' is invalid.", error.Message);
        Assert.Equal("标头名称“X-Test”无效。", new LocaleCatalog("zh-Hans").FormatError(error));
        var wireError = new BridgeError { Code = ErrorCodes.InvalidRequest, Message = error.Message };
        ResourceErrors.Apply(wireError, error);
        var received = ResourceErrors.From(wireError, new InvalidDataException(wireError.Message));
        Assert.Equal(error.Message, received.Message);
        Assert.Equal("标头名称“X-Test”无效。", new LocaleCatalog("zh-Hans").FormatError(received));
        Assert.Same(culture, CultureInfo.CurrentCulture);
        Assert.Same(uiCulture, CultureInfo.CurrentUICulture);
        Assert.Equal("Native details", new LocaleCatalog("zh-Hans").FormatError(new IOException("Native details")));
        wireError.ResourceKey = "Missing.UnknownKey";
        Assert.Equal(error.Message, ResourceErrors.Localize(wireError, "zh-Hans"));
        wireError.ResourceKey = "Validation.HeaderName";
        wireError.MessageArguments = Array.Empty<string>();
        Assert.Equal(error.Message, ResourceErrors.Localize(wireError, "zh-Hans"));
    }

    [Fact]
    public void EveryCompiledCatalogLoadsAndTranslatedTemplatesPreservePlaceholders()
    {
        var assembly = typeof(LocaleCatalog).Assembly;
        var names = assembly.GetManifestResourceNames();
        var prefix = "FiddlerClassicCLI.Localization.en.";
        foreach (var locale in LocaleCatalog.SupportedLocales)
        {
            Assert.Contains("FiddlerClassicCLI.Localization." + locale + ".Locale.resources", names);
        }
        foreach (var name in names.Where(value => value.StartsWith(prefix, StringComparison.Ordinal)
            && value.EndsWith(".resources", StringComparison.Ordinal)))
        {
            var catalogName = name.Substring(prefix.Length, name.Length - prefix.Length - ".resources".Length);
            var englishOnly = catalogName is "Mcp" or "HostSummaries";
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new ResourceReader(stream);
            foreach (DictionaryEntry entry in reader)
            {
                var key = (string)entry.Key;
                var english = Assert.IsType<string>(entry.Value);
                Assert.Equal(english, LocaleCatalog.Lookup(key, LocaleCatalog.DefaultLocale));
                var placeholders = Placeholders(english);
                var values = placeholders.Length == 0
                    ? Array.Empty<object>()
                    : Enumerable.Range(0, placeholders.Max() + 1).Select(index => (object)index).ToArray();
                foreach (var locale in LocaleCatalog.SupportedLocales)
                {
                    if (locale != LocaleCatalog.DefaultLocale)
                    {
                        if (englishOnly)
                        {
                            Assert.Null(LocaleCatalog.Lookup(key, locale));
                            Assert.Equal(english, new LocaleCatalog(locale).Get(key));
                        }
                        else
                        {
                            Assert.True(LocaleCatalog.Lookup(key, locale) is not null,
                                $"Missing resource key '{key}' in locale '{locale}'.");
                        }
                    }
                    var translated = new LocaleCatalog(locale).Get(key);
                    Assert.Equal(placeholders, Placeholders(translated));
                    if (placeholders.Length == 0) continue;
                    Assert.Equal(string.Format(LocaleCatalog.GetFormattingCulture(locale), translated, values),
                        new LocaleCatalog(locale).Get(key, values));
                }
            }
        }
    }

    [Fact]
    public async Task PreferenceReplacementIsAtomicPrivateAndRejectsUnsupportedValues()
    {
#if !NETFRAMEWORK
        if (!OperatingSystem.IsWindows()) return;
#endif
        var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FiddlerClassicCLI-locale-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new LocalePreferenceStore(directory);
            Assert.Equal(System.IO.Path.Combine(directory, "config.json"), store.Path);
            Assert.Equal("system", store.Read());
            store.Save("zh-Hans");
            Assert.Equal("zh-Hans", store.Read());
            Assert.Throws<ArgumentException>(() => store.Save("nl-NL"));
            Assert.Equal("zh-Hans", store.Read());
            await Task.WhenAll(Enumerable.Range(0, 12).Select(index => Task.Run(() =>
            {
                store.Save(index % 2 == 0 ? "en" : "zh-Hans");
                Assert.Contains(store.Read(), new[] { "en", "zh-Hans" });
            })));
            Assert.Single(Directory.GetFiles(directory));
            var acl = new FileInfo(store.Path).GetAccessControl();
            Assert.True(acl.AreAccessRulesProtected);
            var rules = acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
            Assert.Single(rules);
            Assert.Equal(WindowsIdentity.GetCurrent().User, rules[0].IdentityReference);
            Assert.Equal(AccessControlType.Allow, rules[0].AccessControlType);

            // Saving Locale preserves existing config.json fields and normalizes differently-cased locale keys.
            File.WriteAllText(store.Path, "{\"HttpPort\":9123,\"HttpBearerToken\":\"synthetic-existing-token\",\"locale\":\"fr\"}");
            Assert.Equal("fr", store.Read());
            store.Save("ja");
            Assert.Equal("ja", store.Read());
            var updatedJson = File.ReadAllText(store.Path);
            Assert.Contains("9123", updatedJson, StringComparison.Ordinal);
            Assert.Contains("synthetic-existing-token", updatedJson, StringComparison.Ordinal);
            Assert.Contains("\"Locale\"", updatedJson, StringComparison.Ordinal);
            Assert.DoesNotContain("\"locale\"", updatedJson, StringComparison.Ordinal);

            // Read falls back to system on missing, invalid, non-string, corrupt, non-object, oversized, or non-UTF-8 files.
            File.WriteAllText(store.Path, "{\"HttpPort\":8877}");
            Assert.Equal("system", store.Read());
            File.WriteAllText(store.Path, "{\"Locale\":\"unrecognized\"}");
            Assert.Equal("system", store.Read());
            File.WriteAllText(store.Path, "{\"Locale\":123}");
            Assert.Equal("system", store.Read());
            File.WriteAllText(store.Path, "{ not valid json");
            Assert.Equal("system", store.Read());
            Assert.Throws<InvalidDataException>(() => store.Save("en"));
            File.WriteAllText(store.Path, "[\"en\"]");
            Assert.Equal("system", store.Read());
            Assert.Throws<InvalidDataException>(() => store.Save("en"));
            File.WriteAllText(store.Path, new string('x', LocalePreferenceStore.MaxConfigBytes + 16));
            Assert.Equal("system", store.Read());
            Assert.Throws<InvalidDataException>(() => store.Save("en"));
            File.WriteAllBytes(store.Path, new byte[] { 0xff, 0xfe, 0x65, 0x00 });
            Assert.Equal("system", store.Read());
            File.WriteAllText(store.Path, "{\"Locale\":\"en\"}", new System.Text.UTF8Encoding(true));
            Assert.Equal("en", store.Read());
            using (var writer = new FileStream(store.Path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
                Assert.Equal("system", store.Read());
            Assert.Equal("en", store.Read());
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ProtocolValidationCarriesMessageIdentityWithoutChangingCanonicalOutput()
    {
        var failure = new BridgeError();
        Assert.False(ArchivePaths.TryValidate("relative.saz", false, out _, out var code, out var message, failure));
        Assert.Equal(ErrorCodes.InvalidRequest, code);
        Assert.Equal("The archive path must be absolute.", message);
        Assert.Equal("归档路径必须为绝对路径。", ResourceErrors.Localize(failure, "zh-Hans"));
        Assert.False(HttpInputValidation.TryValidateHeader(new HeaderDto { Name = "Bad Name", Value = "value" }, out var headerError, failure));
        Assert.Equal("Header name 'Bad Name' is invalid.", headerError);
        Assert.Equal("标头名称“Bad Name”无效。", ResourceErrors.Localize(failure, "zh-Hans"));
    }

    [Fact]
    public void ProtocolAssemblyContainsUsableCatalogsWithoutSatelliteDependencies()
    {
        var assembly = typeof(BridgeError).Assembly;
        foreach (var locale in LocaleCatalog.SupportedLocales)
        {
            var manager = new ResourceManager("FiddlerClassicCLI.Localization." + locale + ".Validation", assembly);
            var value = manager.GetString("Validation.ArchiveAbsolute", CultureInfo.InvariantCulture);
            Assert.False(string.IsNullOrWhiteSpace(value), $"Missing Validation.ArchiveAbsolute for locale '{locale}'.");
            if (locale == "en")
                Assert.Equal("The archive path must be absolute.", value);
            else if (locale == "zh-Hans")
                Assert.Equal("归档路径必须为绝对路径。", value);
        }
    }

    private static int[] Placeholders(string template) => Regex.Matches(template, @"(?<!\{)\{(\d+)(?:[,:][^}]*)?\}(?!\})")
        .Cast<Match>().Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).Distinct().OrderBy(index => index).ToArray();
}
