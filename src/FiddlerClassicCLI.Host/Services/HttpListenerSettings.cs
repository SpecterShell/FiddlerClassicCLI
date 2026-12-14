// Validates bounded IPv4 listener selections and centralizes HTTP exposure checks.
using System.Net;
using System.Net.Sockets;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Services;

internal static class HttpListenerSettings
{
    internal static void Validate(HostConfiguration configuration)
    {
        if (configuration.HttpBindMode is not (HttpBindModes.Loopback or HttpBindModes.All or HttpBindModes.Selected))
            throw Invalid("HostSettings.InvalidBindMode");
        if (configuration.HttpStartupMode is not (HttpStartupModes.Enabled or HttpStartupModes.Disabled or HttpStartupModes.LastState))
            throw Invalid("HostSettings.InvalidStartupMode");
        if (!HttpAuthenticationModes.IsValid(configuration.HttpAuthenticationMode))
            throw Invalid("HostSettings.InvalidAuthenticationMode");
        var addresses = configuration.HttpBindAddresses;
        if (addresses is null || addresses.Length > HttpListenerLimits.MaximumSelectedAddresses)
            throw Invalid("HostSettings.TooManyListenerAddresses", HttpListenerLimits.MaximumSelectedAddresses);
        if (configuration.HttpBindMode != HttpBindModes.Selected && addresses.Length != 0)
            throw Invalid("HostSettings.ExplicitAddressesRequireSelected");
        if (configuration.HttpBindMode == HttpBindModes.Selected && addresses.Length == 0)
            throw Invalid("HostSettings.SelectedAddressRequired");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var text in addresses)
        {
            if (!IsUnicastAddress(text) || !seen.Add(text))
                throw Invalid("HostSettings.InvalidSelectedAddress");
        }
    }

    internal static bool IsUnicastAddress(string? text)
    {
        if (!IPAddress.TryParse(text, out var address) || address.AddressFamily != AddressFamily.InterNetwork
            || !string.Equals(address.ToString(), text, StringComparison.Ordinal)) return false;
        var bytes = address.GetAddressBytes();
        return bytes[0] > 0 && bytes[0] < 224;
    }

    internal static IPAddress[] GetAddresses(HostConfiguration configuration) => configuration.HttpBindMode switch
    {
        HttpBindModes.All => [IPAddress.Any],
        HttpBindModes.Loopback => [IPAddress.Loopback],
        _ => configuration.HttpBindAddresses.Select(IPAddress.Parse).ToArray()
    };

    internal static bool RequiresEnableConfirmation(HostConfiguration configuration) =>
        configuration.HttpAuthenticationMode == HttpAuthenticationModes.None
        || GetAddresses(configuration).Any(address => !IPAddress.IsLoopback(address));

    /// <summary>Creates the canonical consent failure with its identity for human rendering.</summary>
    /// <param name="configuration">The same validated snapshot whose exposure requires consent.</param>
    /// <returns>A confirmation-required exception retaining the English warning.</returns>
    internal static HttpAdministrationException ExposureWarning(HostConfiguration configuration)
    {
        var key = configuration.HttpAuthenticationMode != HttpAuthenticationModes.None
            ? "HostSettings.RemoteExposureWarning" : "HostSettings.AnonymousExposureWarning";
        return ResourceErrors.Attach(new HttpAdministrationException(
            ErrorCodes.ConfirmationRequired, ResourceText.English(key)), key);
    }

    private static HttpAdministrationException Invalid(string key, params object?[] arguments) =>
        ResourceErrors.Attach(new HttpAdministrationException(
            ErrorCodes.InvalidRequest, ResourceText.English(key, arguments)), key, arguments);
}
