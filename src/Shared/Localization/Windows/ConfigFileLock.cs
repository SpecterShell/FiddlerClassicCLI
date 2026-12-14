// Serializes configuration transactions across .NET Framework and .NET processes for the current user.
#if !NETFRAMEWORK
using System.Runtime.Versioning;
#endif
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace FiddlerClassicCLI.Localization;

internal sealed class ConfigFileLock : IDisposable
{
    private readonly Mutex _mutex;
    private int _disposed;

    private ConfigFileLock(Mutex mutex) => _mutex = mutex;

    /// <summary>
    /// Acquires the cross-process configuration lock for a config.json path.
    /// The caller must dispose it on the acquiring thread without awaiting.
    /// Atomic replacement makes it safe to reload the file after an abandoned owner exits.
    /// </summary>
    /// <param name="configPath">The configuration file whose read-modify-write transaction is protected.</param>
    /// <param name="timeout">An optional override for the five-second acquisition limit.</param>
    /// <param name="createTimeoutException">An optional factory for caller-specific timeout exceptions.</param>
    internal static ConfigFileLock Acquire(
        string configPath,
        TimeSpan? timeout = null,
        Func<Exception>? createTimeoutException = null)
    {
        var mutex = CreateMutex(configPath);
        try
        {
            try
            {
                if (!mutex.WaitOne(timeout ?? TimeSpan.FromSeconds(5)))
                {
                    throw createTimeoutException?.Invoke()
                        ?? ResourceErrors.Attach(
                            new TimeoutException(ResourceText.English("HostErrors.ConfigFileLock.Acquire.TimedOutWaitingForAnotherCLI")),
                            "HostErrors.ConfigFileLock.Acquire.TimedOutWaitingForAnotherCLI");
                }
            }
            catch (AbandonedMutexException)
            {
                // WaitOne transferred ownership. Read the last complete atomic file replacement.
            }

            return new ConfigFileLock(mutex);
        }
        catch
        {
            mutex.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Computes the deterministic cross-runtime kernel mutex name for a configuration file path.
    /// </summary>
    /// <param name="configPath">The configuration file path.</param>
    internal static string GetMutexName(string configPath)
    {
        var fullPath = Path.GetFullPath(configPath);
#if NETFRAMEWORK
        var pathHash = ComputeSha256Hex(fullPath.ToUpperInvariant());
        var sidHash = ComputeSha256Hex(GetCurrentUserSid().Value);
        return "Local\\FiddlerClassicCLI.Config." + sidHash + "." + pathHash;
#else
        if (OperatingSystem.IsWindows())
        {
            var pathHash = ComputeSha256Hex(fullPath.ToUpperInvariant());
            var sidHash = ComputeSha256Hex(GetCurrentUserSid().Value);
            return "Local\\FiddlerClassicCLI.Config." + sidHash + "." + pathHash;
        }

        return "FiddlerClassicCLI.Config." + ComputeSha256Hex(fullPath);
#endif
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            _mutex.ReleaseMutex();
        }
        finally
        {
            _mutex.Dispose();
        }
    }

    private static Mutex CreateMutex(string configPath)
    {
        var name = GetMutexName(configPath);
#if NETFRAMEWORK
        return new Mutex(false, name, out _, CreateCurrentUserMutexSecurity());
#else
        if (OperatingSystem.IsWindows())
        {
            return MutexAcl.Create(initiallyOwned: false, name, out _, CreateCurrentUserMutexSecurity());
        }

        return new Mutex(false, name);
#endif
    }

#if !NETFRAMEWORK
    [SupportedOSPlatform("windows")]
#endif
    private static MutexSecurity CreateCurrentUserMutexSecurity()
    {
        var security = new MutexSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new MutexAccessRule(
            GetCurrentUserSid(),
            MutexRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new MutexAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            MutexRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new MutexAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            MutexRights.FullControl,
            AccessControlType.Allow));
        return security;
    }

#if !NETFRAMEWORK
    [SupportedOSPlatform("windows")]
#endif
    private static SecurityIdentifier GetCurrentUserSid()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User ?? throw ResourceErrors.Attach(
            new InvalidOperationException(ResourceText.English("Locale.UserSidUnavailable")),
            "Locale.UserSidUnavailable");
    }

    private static string ComputeSha256Hex(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
#if NETFRAMEWORK
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty);
#else
        return Convert.ToHexString(SHA256.HashData(bytes));
#endif
    }
}
