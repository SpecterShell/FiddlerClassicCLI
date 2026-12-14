// Reads and saves the presentation language preference in config.json without contacting or starting the daemon.
using System.CommandLine;
using FiddlerClassicCLI.Localization;

namespace FiddlerClassicCLI.Host.Cli;

internal static class LocaleCommands
{
    /// <summary>Creates locale show/set using an injectable current-user config.json preference store.</summary>
    /// <param name="store">The config.json preference store synchronized across processes without contacting the daemon.</param>
    /// <param name="json">The inherited structured-output switch.</param>
    /// <param name="invocationLocale">The recursive per-invocation language override.</param>
    internal static Command Create(LocalePreferenceStore store, Option<bool> json, Option<string?> invocationLocale)
    {
        var locale = new Command("locale", ResourceText.Current("Cli.LocaleGroup"));
        var show = new Command("show", ResourceText.Current("Cli.LocaleShow"));
        show.SetAction(parse => Write(store, parse.GetValue(json), parse.GetValue(invocationLocale)));
        var set = new Command("set", ResourceText.Current("Cli.LocaleSet"));
        var preference = new Argument<string>("preference")
        {
            Description = ResourceText.Current("Cli.LocalePreference")
        };
        preference.Validators.Add(result =>
        {
            foreach (var token in result.Tokens)
                if (CliLocale.Validate(token.Value) is string error) result.AddError(error);
        });
        set.Arguments.Add(preference);
        set.SetAction(parse =>
        {
            try
            {
                store.Save(parse.GetRequiredValue(preference));
                return Write(store, parse.GetValue(json), parse.GetValue(invocationLocale));
            }
            catch (Exception error)
            {
                return CliOutput.Error(error, parse.GetValue(json));
            }
        });
        locale.Subcommands.Add(show);
        locale.Subcommands.Add(set);
        return locale;
    }

    private static int Write(LocalePreferenceStore store, bool json, string? invocationLocale)
    {
        var preference = store.Read();
        var result = new { preference, effectiveLocale = LocaleSelection.Resolve(invocationLocale, preference) };
        CliOutput.Write(result, json, () =>
            Console.WriteLine(ResourceText.Current("Cli.LocaleResult", preference, result.effectiveLocale)));
        return ExitCodes.Success;
    }
}
