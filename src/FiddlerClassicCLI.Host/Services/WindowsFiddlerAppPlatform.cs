// Uses current-user Windows process handles and normal window-close requests for explicit Fiddler lifecycle commands.
using FiddlerClassicCLI.Localization;
using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Principal;
using Windows.Win32;
using Windows.Win32.Security;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Protocol;
using Microsoft.Win32.SafeHandles;

namespace FiddlerClassicCLI.Host.Services;

[SupportedOSPlatform("windows")]
internal sealed class WindowsFiddlerAppPlatform : IFiddlerAppPlatform
{
    private readonly FiddlerEnvironment _environment = new();

    public IReadOnlyList<FiddlerInstallation> FindInstallations(string? executablePath) =>
        _environment.FindInstallations(executablePath);

    /// <summary>Retains handles only to verified Fiddler processes owned by this user in this Windows session.</summary>
    /// <returns>Process leases that the caller must dispose, including when selection fails.</returns>
    public IReadOnlyList<IFiddlerAppProcess> GetProcesses()
    {
        var result = new List<IFiddlerAppProcess>();
        using var current = Process.GetCurrentProcess();
        var processes = Process.GetProcessesByName("Fiddler");
        try
        {
            foreach (var process in processes)
            {
                try
                {
                    if (process.SessionId != current.SessionId || !IsOwnedByCurrentUser(process))
                    {
                        continue;
                    }

                    // SafeHandle stays open in the lease. Windows cannot recycle the process identity
                    // while it is held, so selection and a later close do not target a reused PID.
                    var path = process.MainModule?.FileName;
                    if (path is null || !Path.GetFileName(path).Equals("Fiddler.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        throw ResourceErrors.Attach(new Win32Exception(ResourceText.English("HostErrors.WindowsFiddlerAppPlatform.GetProcesses.TheFiddlerExecutablePathCouldNot")), "HostErrors.WindowsFiddlerAppPlatform.GetProcesses.TheFiddlerExecutablePathCouldNot");
                    }

                    var version = _environment.GetInstalledVersion(path);
                    result.Add(new WindowsAppProcess(process,
                        new(process.Id, path, version, FiddlerEnvironment.IsSupportedVersion(version))));
                }
                catch (Exception exception) when (exception is InvalidOperationException or Win32Exception && TryHasExited(process))
                {
                    // A process that exited during discovery is not a target.
                }
            }

            return result;
        }
        catch (Exception exception) when (exception is Win32Exception or UnauthorizedAccessException)
        {
            foreach (var lease in result)
            {
                lease.Dispose();
            }
            result.Clear();
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Unavailable,
                ResourceText.English("HostErrors.WindowsFiddlerAppPlatform.GetProcesses.CannotVerifyAccessToAFiddler"), exception), "HostErrors.WindowsFiddlerAppPlatform.GetProcesses.CannotVerifyAccessToAFiddler");
        }
        catch
        {
            foreach (var lease in result)
            {
                lease.Dispose();
            }
            result.Clear();
            throw;
        }
        finally
        {
            foreach (var process in processes)
            {
                if (!result.OfType<WindowsAppProcess>().Any(lease => ReferenceEquals(lease.Process, process)))
                {
                    process.Dispose();
                }
            }
        }
    }

    /// <summary>Serializes app mutations across CLI processes without a thread-affine mutex or daemon startup.</summary>
    /// <returns>A user-only pipe lease held through close and restart waits.</returns>
    public IDisposable AcquireOperation()
    {
        try
        {
            return new NamedPipeServerStream(PipeNames.ForCurrentUser() + ".app-lifecycle",
                PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
                PipeOptions.FirstPipeInstance | PipeOptions.CurrentUserOnly);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Conflict,
                ResourceText.English("HostErrors.WindowsFiddlerAppPlatform.AcquireOperation.AnotherFiddlerAppCommandIsIn"), exception), "HostErrors.WindowsFiddlerAppPlatform.AcquireOperation.AnotherFiddlerAppCommandIsIn");
        }
    }

    public int Start(string executablePath)
    {
        using var process = Process.Start(CreateStartInfo(executablePath))
            ?? throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Unavailable, ResourceText.English("HostErrors.WindowsFiddlerAppPlatform.Start.WindowsDidNotReturnAFiddler")), "HostErrors.WindowsFiddlerAppPlatform.Start.WindowsDidNotReturnAFiddler");
        return process.Id;
    }

    internal static ProcessStartInfo CreateStartInfo(string executablePath)
    {
        var start = new ProcessStartInfo(executablePath)
        {
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(executablePath)!,
            WindowStyle = ProcessWindowStyle.Normal
        };
        start.ArgumentList.Add("-noattach");
        return start;
    }

    /// <summary>Verifies the process token before exposing a target. The Process retains its native handle.</summary>
    /// <param name="process">A local process whose handle remains owned by the caller.</param>
    internal static bool IsOwnedByCurrentUser(Process process)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
        {
            throw new PlatformNotSupportedException();
        }

        if (!PInvoke.OpenProcessToken(process.SafeHandle, TOKEN_ACCESS_MASK.TOKEN_QUERY, out var token))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        using (token)
        using (var owner = new WindowsIdentity(token.DangerousGetHandle()))
        using (var current = WindowsIdentity.GetCurrent())
        {
            var currentSid = current.User ?? throw ResourceErrors.Attach(new Win32Exception(ResourceText.English("HostErrors.WindowsFiddlerAppPlatform.IsOwnedByCurrentUser.TheCurrentWindowsUserSIDIs")), "HostErrors.WindowsFiddlerAppPlatform.IsOwnedByCurrentUser.TheCurrentWindowsUserSIDIs");
            var ownerSid = owner.User ?? throw ResourceErrors.Attach(new Win32Exception(ResourceText.English("HostErrors.WindowsFiddlerAppPlatform.IsOwnedByCurrentUser.TheProcessOwnerSIDIsUnavailable")), "HostErrors.WindowsFiddlerAppPlatform.IsOwnedByCurrentUser.TheProcessOwnerSIDIsUnavailable");
            return ownerSid.Equals(currentSid);
        }
    }

    private static bool TryHasExited(Process process)
    {
        try
        {
            return process.HasExited;
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    private sealed class WindowsAppProcess(Process process, FiddlerAppProcessInfo info) : IFiddlerAppProcess
    {
        internal Process Process => process;
        public FiddlerAppProcessInfo Info => info;
        public bool HasExited => process.HasExited;
        public bool CloseMainWindow() => process.CloseMainWindow();
        public Task WaitForExitAsync(CancellationToken cancellationToken) => process.WaitForExitAsync(cancellationToken);
        public void Dispose() => process.Dispose();
    }
}
