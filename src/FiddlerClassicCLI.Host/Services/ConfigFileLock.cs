// Wraps the shared cross-process configuration lock with Host HTTP administration timeout errors.
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Services;

internal sealed class ConfigFileLock : IDisposable
{
    private readonly FiddlerClassicCLI.Localization.ConfigFileLock _inner;

    private ConfigFileLock(FiddlerClassicCLI.Localization.ConfigFileLock inner) => _inner = inner;

    /// <summary>
    /// Acquires the shared cross-process configuration lock. The caller must dispose it on this thread without awaiting.
    /// Atomic replacement makes it safe to reload the file after a previous owner exits unexpectedly.
    /// </summary>
    /// <param name="configPath">The configuration file whose complete transaction is protected.</param>
    /// <param name="timeout">An optional test override for the five-second acquisition limit.</param>
    public static ConfigFileLock Acquire(string configPath, TimeSpan? timeout = null)
    {
        return new ConfigFileLock(FiddlerClassicCLI.Localization.ConfigFileLock.Acquire(
            configPath,
            timeout,
            static () => ResourceErrors.Attach(
                new HttpAdministrationException(
                    ErrorCodes.Timeout,
                    ResourceText.English("HostErrors.ConfigFileLock.Acquire.TimedOutWaitingForAnotherCLI")),
                "HostErrors.ConfigFileLock.Acquire.TimedOutWaitingForAnotherCLI")));
    }

    public void Dispose() => _inner.Dispose();
}
