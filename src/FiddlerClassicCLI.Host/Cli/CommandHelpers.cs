// Shares CLI option validation, confirmation errors, and queued-request output.
using System.CommandLine;
using System.Globalization;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Cli;

internal static class CommandHelpers
{
    /// <summary>Preserves resource metadata when a local validation failure becomes a bridge-shaped error.</summary>
    /// <param name="error">The original exception with canonical message and optional resource metadata.</param>
    internal static Bridge.BridgeClientException InvalidRequest(Exception error)
    {
        var wrapped = new Bridge.BridgeClientException(ErrorCodes.InvalidRequest, error.Message);
        ResourceErrors.Copy(error, wrapped);
        return wrapped;
    }

    /// <summary>Preserves resource metadata when a missing caller-supplied input file becomes a bridge-shaped error.</summary>
    /// <param name="error">The original missing-file exception with optional resource metadata.</param>
    internal static Bridge.BridgeClientException NotFound(Exception error)
    {
        var wrapped = new Bridge.BridgeClientException(ErrorCodes.NotFound, error.Message);
        ResourceErrors.Copy(error, wrapped);
        return wrapped;
    }

    public static int ConfirmationRequired(bool json)
    {
        return CliOutput.Error(
            ResourceErrors.Attach(new Bridge.BridgeClientException(ErrorCodes.ConfirmationRequired,
                ResourceText.English("Cli.ConfirmationRequired")),
                "Cli.ConfirmationRequired"),
            json);
    }

    public static Option<int?> NullableIntOption(string name, string description)
    {
        return new Option<int?>(name) { Description = description };
    }

    public static Option<string?> NullableStringOption(string name, string description)
    {
        return new Option<string?>(name) { Description = description };
    }

    /// <summary>
    /// Creates the shared bounded timeout for waits, including application shutdown.
    /// </summary>
    public static Option<int> CreateTimeoutOption()
    {
        var option = new Option<int>("--timeout")
        {
            Description = ResourceText.Current("Cli.WaitTimeout"),
            DefaultValueFactory = _ => ProtocolConstants.DefaultWaitMilliseconds / 1000
        };
        AddRangeValidator(option, 1, ProtocolConstants.MaxWaitMilliseconds / 1000, "Timeout", "seconds");
        return option;
    }

    /// <summary>
    /// Creates an optional HTTP port with identical validation for both listener command groups.
    /// </summary>
    /// <param name="description">The command-specific help text, including any configured default.</param>
    public static Option<int?> CreatePortOption(string description)
    {
        var option = new Option<int?>("--port", "-p") { Description = description };
        AddRangeValidator(option, 1, 65535, "Port");
        return option;
    }

    public static void AddOptions(Command command, params Option[] options)
    {
        foreach (var option in options)
        {
            command.Options.Add(option);
        }
    }

    /// <summary>Validates integer bounds after a successful conversion, leaving missing and malformed values to the parser.</summary>
    /// <typeparam name="T">The integer or nullable integer option type.</typeparam>
    /// <param name="option">The numeric option to validate.</param>
    /// <param name="minimum">The inclusive lower bound.</param>
    /// <param name="maximum">The inclusive upper bound.</param>
    /// <param name="label">The name used in a range error.</param>
    /// <param name="unit">The optional unit displayed after the range.</param>
    public static void AddRangeValidator<T>(Option<T> option, int minimum, int maximum, string label, string? unit = null)
    {
        option.Validators.Add(result =>
        {
            if (result.Tokens.Count != 1 || !int.TryParse(result.Tokens[0].Value,
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                return;
            }
            if (value < minimum || value > maximum)
            {
                result.AddError(ResourceText.Current(unit is null ? "Cli.Range" : "Cli.RangeWithUnit",
                    ResourceText.Current("Cli.RangeLabel." + label), minimum, maximum,
                    unit is null ? string.Empty : ResourceText.Current("Cli.Unit." + unit)));
            }
        });
    }

    /// <summary>
    /// Writes the common replay and composition outcome, including optional result correlation.
    /// </summary>
    /// <param name="result">The queued request and any captured-session or timeout result.</param>
    public static void WriteQueuedResult(CliQueuedResult result)
    {
        Console.WriteLine(CliTerminalText.Sanitize(ResourceErrors.Localize(new BridgeError
        {
            Message = result.Queued.Message,
            ResourceKey = result.Queued.ResourceKey,
            MessageArguments = result.Queued.MessageArguments
        }, ResourceText.Locale)));
        if (result.CapturedSession != null)
        {
            Console.WriteLine(ResourceText.Current("CliSession.CapturedSession", result.CapturedSession.Id,
                result.CapturedSession.StatusCode, CliTerminalText.Sanitize(result.CapturedSession.Url)));
        }
        else if (result.TimedOut)
        {
            Console.WriteLine(ResourceText.Current("CliSession.RequestWaitTimedOut"));
        }
    }
}
