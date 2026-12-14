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
    [InlineData("zh-CN", "zh-CN")]
    [InlineData("zh-SG", "zh-CN")]
    [InlineData("zh-Hans", "zh-CN")]
    [InlineData("zh-Hans-MY", "zh-CN")]
    [InlineData("zh-TW", "en-US")]
    [InlineData("zh-Hant", "en-US")]
    [InlineData("en-GB", "en-US")]
    [InlineData("de-DE", "en-US")]
    public void ResolvesSupportedDisplayCultures(string culture, string expected)
    {
        Assert.Equal(expected, LocaleSelection.Resolve(systemCulture: CultureInfo.GetCultureInfo(culture)));
    }

    [Fact]
    public void OverrideThenPreferenceThenDisplayLanguageDetermineLocale()
    {
        var chinese = CultureInfo.GetCultureInfo("zh-CN");
        var english = CultureInfo.GetCultureInfo("en-US");
        Assert.Equal("en-US", LocaleSelection.Resolve("en-US", "zh-CN", chinese));
        Assert.Equal("zh-CN", LocaleSelection.Resolve(null, "zh-CN", english));
        Assert.Equal("zh-CN", LocaleSelection.Resolve("system", "en-US", chinese));
        Assert.Equal("zh-CN", LocaleSelection.Resolve(null, "system", chinese));
        Assert.Equal("en-US", LocaleSelection.NormalizePreference("EN-us"));
        Assert.Equal("zh-CN", LocaleSelection.NormalizePreference("ZH-cn"));
        var error = Assert.Throws<ArgumentException>(() => LocaleSelection.NormalizePreference("zh-TW"));
        Assert.Equal("Locale must be system, en-US, or zh-CN.", error.Message);
        Assert.Contains("语言", new LocaleCatalog("zh-CN").FormatError(error));
    }

    [Fact]
    public void CatalogLookupAndErrorPresentationLeaveThreadCulturesAndEnglishMessagesIntact()
    {
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        var error = ResourceErrors.Attach(new InvalidDataException(ResourceText.English("Validation.HeaderName", "X-Test")),
            "Validation.HeaderName", "X-Test");
        Assert.Equal("Header name 'X-Test' is invalid.", error.Message);
        Assert.Equal("标头名称“X-Test”无效。", new LocaleCatalog("zh-CN").FormatError(error));
        var wireError = new BridgeError { Code = ErrorCodes.InvalidRequest, Message = error.Message };
        ResourceErrors.Apply(wireError, error);
        var received = ResourceErrors.From(wireError, new InvalidDataException(wireError.Message));
        Assert.Equal(error.Message, received.Message);
        Assert.Equal("标头名称“X-Test”无效。", new LocaleCatalog("zh-CN").FormatError(received));
        Assert.Same(culture, CultureInfo.CurrentCulture);
        Assert.Same(uiCulture, CultureInfo.CurrentUICulture);
        Assert.Equal("Native details", new LocaleCatalog("zh-CN").FormatError(new IOException("Native details")));
        wireError.ResourceKey = "Missing.UnknownKey";
        Assert.Equal(error.Message, ResourceErrors.Localize(wireError, "zh-CN"));
        wireError.ResourceKey = "Validation.HeaderName";
        wireError.MessageArguments = Array.Empty<string>();
        Assert.Equal(error.Message, ResourceErrors.Localize(wireError, "zh-CN"));
    }

    [Fact]
    public void EveryCompiledCatalogLoadsAndTranslatedTemplatesPreservePlaceholders()
    {
        var assembly = typeof(LocaleCatalog).Assembly;
        var names = assembly.GetManifestResourceNames();
        var prefix = "FiddlerClassicCLI.Localization.en-US.";
        Assert.Contains(prefix + "Locale.resources", names);
        Assert.Contains("FiddlerClassicCLI.Localization.zh-CN.Locale.resources", names);
        foreach (var name in names.Where(value => value.StartsWith(prefix, StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new ResourceReader(stream);
            foreach (DictionaryEntry entry in reader)
            {
                var key = (string)entry.Key;
                var english = Assert.IsType<string>(entry.Value);
                Assert.Equal(english, LocaleCatalog.Lookup(key, "en-US"));
                var translated = new LocaleCatalog("zh-CN").Get(key);
                var placeholders = Placeholders(english);
                Assert.Equal(placeholders, Placeholders(translated));
                if (placeholders.Length == 0) continue;
                var values = Enumerable.Range(0, placeholders.Max() + 1).Select(index => (object)index).ToArray();
                Assert.Equal(string.Format(CultureInfo.GetCultureInfo("en-US"), english, values),
                    new LocaleCatalog("en-US").Get(key, values));
                Assert.Equal(string.Format(CultureInfo.GetCultureInfo("zh-CN"), translated, values),
                    new LocaleCatalog("zh-CN").Get(key, values));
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
            Assert.Equal("system", store.Read());
            store.Save("zh-CN");
            Assert.Equal("zh-CN", store.Read());
            Assert.Throws<ArgumentException>(() => store.Save("fr-FR"));
            Assert.Equal("zh-CN", store.Read());
            await Task.WhenAll(Enumerable.Range(0, 12).Select(index => Task.Run(() =>
            {
                store.Save(index % 2 == 0 ? "en-US" : "zh-CN");
                Assert.Contains(store.Read(), new[] { "en-US", "zh-CN" });
            })));
            Assert.Single(Directory.GetFiles(directory));
            var acl = new FileInfo(store.Path).GetAccessControl();
            Assert.True(acl.AreAccessRulesProtected);
            var rules = acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
            Assert.Single(rules);
            Assert.Equal(WindowsIdentity.GetCurrent().User, rules[0].IdentityReference);
            Assert.Equal(AccessControlType.Allow, rules[0].AccessControlType);
            File.WriteAllText(store.Path, "unrecognized");
            Assert.Equal("system", store.Read());
            File.WriteAllText(store.Path, new string('x', 1024));
            Assert.Equal("system", store.Read());
            File.WriteAllBytes(store.Path, new byte[] { 0xff, 0xfe, 0x65, 0x00 });
            Assert.Equal("system", store.Read());
            File.WriteAllText(store.Path, "en-US", new System.Text.UTF8Encoding(true));
            Assert.Equal("en-US", store.Read());
            using (var writer = new FileStream(store.Path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
                Assert.Equal("system", store.Read());
            Assert.Equal("en-US", store.Read());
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
        Assert.Equal("归档路径必须为绝对路径。", ResourceErrors.Localize(failure, "zh-CN"));
        Assert.False(HttpInputValidation.TryValidateHeader(new HeaderDto { Name = "Bad Name", Value = "value" }, out var headerError, failure));
        Assert.Equal("Header name 'Bad Name' is invalid.", headerError);
        Assert.Equal("标头名称“Bad Name”无效。", ResourceErrors.Localize(failure, "zh-CN"));
    }

    [Fact]
    public void ProtocolAssemblyContainsUsableCatalogsWithoutSatelliteDependencies()
    {
        var assembly = typeof(BridgeError).Assembly;
        foreach (var locale in new[] { "en-US", "zh-CN" })
        {
            var manager = new ResourceManager("FiddlerClassicCLI.Localization." + locale + ".Validation", assembly);
            var expected = locale == "zh-CN" ? "归档路径必须为绝对路径。" : "The archive path must be absolute.";
            Assert.Equal(expected, manager.GetString("Validation.ArchiveAbsolute", CultureInfo.InvariantCulture));
        }
    }

    private static int[] Placeholders(string template) => Regex.Matches(template, @"(?<!\{)\{(\d+)(?:[,:][^}]*)?\}(?!\})")
        .Cast<Match>().Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).Distinct().OrderBy(index => index).ToArray();
}
