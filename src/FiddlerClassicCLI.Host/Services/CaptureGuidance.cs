// Shares capture command guidance across CLI help and MCP tool descriptions.
using FiddlerClassicCLI.Localization;

namespace FiddlerClassicCLI.Host.Services;

internal static class CaptureGuidance
{
    public const string GroupKey = "Cli.CaptureGroup";
    public const string StartKey = "Cli.CaptureStart";
    public const string StopKey = "Cli.CaptureStop";

    public static string Group => ResourceText.Current(GroupKey);
    public static string Start => ResourceText.Current(StartKey);
    public static string Stop => ResourceText.Current(StopKey);
}
