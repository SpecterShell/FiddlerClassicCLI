// Shares daemon ownership with offline administration so startup cannot race configuration fallback.
using System.IO.Pipes;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Daemon;

internal static class DaemonOwnership
{
    /// <summary>Claims the user-only ownership pipe, or returns null when absence cannot be established.</summary>
    /// <param name="pipeName">The daemon control pipe whose ownership is being claimed.</param>
    /// <returns>A lease that must remain open for the daemon lifetime or the complete offline operation.</returns>
    public static NamedPipeServerStream? TryAcquire(string pipeName)
    {
        try
        {
            var ownershipPipeName = DaemonPipeNames.OwnershipPipeName(pipeName);
            if (OperatingSystem.IsWindows())
            {
                return NamedPipeServerStreamAcl.Create(
                    ownershipPipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.FirstPipeInstance,
                    0,
                    0,
                    DaemonServer.CreateCurrentUserPipeSecurity());
            }

            return new NamedPipeServerStream(
                ownershipPipeName,
                PipeDirection.InOut,
                1,
                PipeTransmissionMode.Byte,
                PipeOptions.FirstPipeInstance | PipeOptions.CurrentUserOnly);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A busy or inaccessible owner is never evidence that the daemon has stopped.
            return null;
        }
    }
}
