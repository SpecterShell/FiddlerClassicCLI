// Selects CLI presentation language before parsing and keeps JSON parser diagnostics canonical.
using System.CommandLine;
using System.Globalization;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Cli;

internal static class CliLocale
{
    // Disable System.CommandLine's @response-file expansion so literal '@...' traffic bodies, URLs, and filters work as data.
    internal static readonly ParserConfiguration ParserConfiguration = new()
    {
        ResponseFileTokenReplacer = null
    };
    /// <summary>Selects presentation culture without changing numeric or traffic parsing culture.</summary>
    /// <param name="arguments">Original arguments, including recursive --locale occurrences.</param>
    /// <param name="store">The independent current-user language preference.</param>
    internal static void Initialize(string[] arguments, LocalePreferenceStore store)
    {
        string? preference = null;
        for (var index = 0; index < arguments.Length && arguments[index] != "--"; index++)
        {
            var token = arguments[index];
            string? value = null;
            if (token == "--locale" && index + 1 < arguments.Length)
                value = arguments[++index];
            else if (token.StartsWith("--locale=", StringComparison.Ordinal)
                || token.StartsWith("--locale:", StringComparison.Ordinal))
                value = token["--locale=".Length..];
            if (value is null) continue;
            try { preference = LocaleSelection.NormalizePreference(value); }
            catch (ArgumentException)
            {
                // The command parser reports malformed preferences before any action can execute.
            }
        }
        ResourceText.Locale = LocaleSelection.Resolve(preference, preference is null ? store.Read() : null);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(ResourceText.Locale);
    }

    /// <summary>Invokes valid commands and reparses JSON failures under English without executing actions.</summary>
    /// <param name="arguments">Unmodified command tokens.</param>
    /// <param name="actions">Host operations used to compose both command trees.</param>
    /// <param name="daemon">Daemon operations, never called by the diagnostic reparse.</param>
    /// <param name="store">The preference store passed to config locale commands.</param>
    internal static int Invoke(string[] arguments, CliActions actions, DaemonClient daemon, LocalePreferenceStore store)
    {
        var root = CommandFactory.Create(actions, daemon, localeStore: store);
        var parsed = root.Parse(arguments, ParserConfiguration);
        if (parsed.Errors.Count == 0)
        {
            try
            {
                return parsed.Invoke(new InvocationConfiguration { EnableDefaultExceptionHandler = false });
            }
            catch (OperationCanceledException)
            {
                return ExitCodes.Failure;
            }
            catch (Exception exception)
            {
                return CliOutput.Error(exception, IsJsonRequested(root, parsed, arguments));
            }
        }

        if (!IsJsonRequested(root, parsed, arguments))
        {
            parsed.Invoke(new InvocationConfiguration { Output = Console.Error, Error = Console.Error });
            return ExitCodes.Usage;
        }

        var locale = ResourceText.Locale;
        var uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            ResourceText.Locale = LocaleCatalog.DefaultLocale;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(LocaleCatalog.DefaultLocale);
            var canonical = CommandFactory.Create(actions, daemon, localeStore: store).Parse(arguments, ParserConfiguration);
            return CliOutput.Error(new BridgeClientException(ErrorCodes.InvalidRequest,
                string.Join(Environment.NewLine, canonical.Errors.Select(error => error.Message))), json: true);
        }
        finally
        {
            ResourceText.Locale = locale;
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }

    private static bool IsJsonRequested(RootCommand root, ParseResult parsed, string[] arguments)
    {
        var jsonOption = (Option<bool>)root.Options.Single(option => option.Name == "--json");
        bool json;
        try { json = parsed.GetValue(jsonOption); }
        catch (InvalidOperationException)
        {
            // A malformed boolean still requests structured diagnostics, but must never invoke an action.
            json = parsed.GetResult(jsonOption) is { Implicit: false };
        }
        if (parsed.GetResult(jsonOption) is not { Implicit: false })
            json = RequestsJsonDiagnostics(arguments);
        return json;
    }

    /// <summary>Recovers output intent when a missing option value consumes the JSON token.</summary>
    /// <param name="arguments">Original tokens, considered only before the end-of-options marker.</param>
    /// <returns>True for a requested or malformed JSON switch, false for an explicit false value.</returns>
    private static bool RequestsJsonDiagnostics(string[] arguments)
    {
        var requested = false;
        for (var index = 0; index < arguments.Length && arguments[index] != "--"; index++)
        {
            var token = arguments[index];
            string? value;
            if (token == "--json")
                value = index + 1 < arguments.Length && bool.TryParse(arguments[index + 1], out _)
                    ? arguments[index + 1] : null;
            else if (token.StartsWith("--json=", StringComparison.Ordinal)
                || token.StartsWith("--json:", StringComparison.Ordinal))
                value = token["--json=".Length..];
            else continue;
            requested = value is null || !bool.TryParse(value, out var enabled) || enabled;
        }
        return requested;
    }

    /// <summary>Rejects unsupported preferences while accepting supported spellings case-insensitively.</summary>
    /// <param name="value">The supplied preference token.</param>
    /// <returns>A localized parser error, or null for a valid preference.</returns>
    internal static string? Validate(string value)
    {
        try { LocaleSelection.NormalizePreference(value); return null; }
        catch (ArgumentException error) { return ResourceErrors.Localize(error, ResourceText.Locale); }
    }
}
