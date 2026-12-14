// Exchanges one framed JSON request and response over a Windows named pipe.
using FiddlerClassicCLI.Localization;
using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.Versioning;
using System.Security.Principal;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Bridge;

internal static class NamedPipeFrameClient
{
    /// <summary>
    /// Connects to a local pipe, writes one framed request, and reads one required framed response.
    /// </summary>
    /// <param name="pipeName">The local Windows pipe name.</param>
    /// <param name="requestJson">The complete JSON request payload.</param>
    /// <param name="cancellationToken">Cancels connection, write, or read work.</param>
    /// <param name="onConnected">Optionally records that a pipe endpoint was reached, before owner verification.</param>
    /// <param name="connectTimeout">Optional bounded connection timeout independent of the overall operation deadline.</param>
    public static async Task<string> ExchangeAsync(
        string pipeName,
        string requestJson,
        CancellationToken cancellationToken,
        Action? onConnected = null,
        TimeSpan? connectTimeout = null)
    {
        await using var pipe = new NamedPipeClientStream(
            ".",
            pipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous,
            TokenImpersonationLevel.Anonymous);

        if (connectTimeout.HasValue)
        {
            var timeoutMs = Math.Max(1, (int)Math.Min(int.MaxValue, Math.Ceiling(connectTimeout.Value.TotalMilliseconds)));
            await pipe.ConnectAsync(timeoutMs, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await pipe.ConnectAsync(cancellationToken).ConfigureAwait(false);
        }

        // Record connection immediately after ConnectAsync so pipe-owner verification failures stay terminal
        // and are never misclassified as daemon or bridge absence.
        onConnected?.Invoke();
        VerifyPipeOwner(pipe);
        await FrameCodec.WriteAsync(pipe, requestJson, cancellationToken).ConfigureAwait(false);
        return await FrameCodec.ReadAsync(pipe, cancellationToken).ConfigureAwait(false)
            ?? throw ResourceErrors.Attach(new IOException(ResourceText.English("HostErrors.NamedPipeFrameClient.ExchangeAsync.TheNamedPipePeerClosedThe")), "HostErrors.NamedPipeFrameClient.ExchangeAsync.TheNamedPipePeerClosedThe");
    }

    /// <summary>
    /// Verifies that the connected named pipe is owned by the current Windows user account SID before writing any frame.
    /// </summary>
    /// <param name="pipe">The connected named-pipe client stream.</param>
    internal static void VerifyPipeOwner(NamedPipeClientStream pipe)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var current = WindowsIdentity.GetCurrent();
        var userSid = current.User;
        if (userSid is null)
        {
            throw PipeOwnerMismatch();
        }

        SecurityIdentifier? pipeOwner;
        try
        {
            pipeOwner = pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException or InvalidOperationException or Win32Exception)
        {
            throw PipeOwnerMismatch(exception);
        }

        if (!IsAllowedPipeOwner(pipeOwner, userSid))
        {
            throw PipeOwnerMismatch();
        }
    }

    /// <summary>
    /// Requires an exact account-SID match with the current Windows user, rejecting shared group SIDs such as BUILTIN\Administrators.
    /// </summary>
    [SupportedOSPlatform("windows")]
    internal static bool IsAllowedPipeOwner(SecurityIdentifier? pipeOwner, SecurityIdentifier? currentUserSid)
    {
        return pipeOwner is not null
            && currentUserSid is not null
            && pipeOwner.Equals(currentUserSid);
    }

    private static UnauthorizedAccessException PipeOwnerMismatch(Exception? inner = null)
    {
        return ResourceErrors.Attach(
            new UnauthorizedAccessException(ResourceText.English("HostErrors.NamedPipeFrameClient.PipeOwnerMismatch"), inner),
            "HostErrors.NamedPipeFrameClient.PipeOwnerMismatch");
    }
}
