// Stages file exports privately into a short sibling temporary file and preserves destination ACLs on overwrite.
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Services;

internal sealed class StagedFileOutput : IAsyncDisposable
{
    private readonly string? _temporaryPath;
    private readonly bool _overwrite;
    private readonly bool _confirmOverwrite;
    private bool _committed;
    private bool _retainTemporaryFile;
    private bool _disposed;

    private StagedFileOutput(Stream stream, string resolvedPath, string? temporaryPath, bool overwrite, bool confirmOverwrite)
    {
        Stream = stream;
        ResolvedPath = resolvedPath;
        _temporaryPath = temporaryPath;
        _overwrite = overwrite;
        _confirmOverwrite = confirmOverwrite;
    }

    public Stream Stream { get; }
    public string ResolvedPath { get; }

    internal string? TemporaryPath => _temporaryPath;

    /// <summary>
    /// Opens stdout directly for <c>-</c>, or creates a private current-user sibling staging file for filesystem paths.
    /// </summary>
    /// <param name="outputPath">The destination file path or <c>-</c> for stdout.</param>
    /// <param name="overwrite">Whether replacing an existing destination file is permitted.</param>
    /// <param name="confirmOverwrite">Whether the caller explicitly confirmed replacing an existing destination file.</param>
    public static StagedFileOutput Open(string outputPath, bool overwrite, bool confirmOverwrite)
    {
        if (outputPath == "-")
        {
            return new StagedFileOutput(Console.OpenStandardOutput(), "-", temporaryPath: null, overwrite, confirmOverwrite);
        }

        var resolvedPath = Path.GetFullPath(outputPath);
        if (Directory.Exists(resolvedPath))
        {
            throw ResourceErrors.Attach(
                new BridgeClientException(ErrorCodes.Conflict, ResourceText.English("HostErrors.StagedFileOutput.FileAlreadyExists", resolvedPath)),
                "HostErrors.StagedFileOutput.FileAlreadyExists",
                resolvedPath);
        }

        if (File.Exists(resolvedPath))
        {
            if (!overwrite)
            {
                throw ResourceErrors.Attach(
                    new BridgeClientException(ErrorCodes.Conflict, ResourceText.English("HostErrors.StagedFileOutput.FileAlreadyExists", resolvedPath)),
                    "HostErrors.StagedFileOutput.FileAlreadyExists",
                    resolvedPath);
            }

            if (!confirmOverwrite)
            {
                throw ResourceErrors.Attach(
                    new BridgeClientException(ErrorCodes.ConfirmationRequired, ResourceText.English("Cli.ConfirmationRequired")),
                    "Cli.ConfirmationRequired");
            }
        }

        var directory = Path.GetDirectoryName(resolvedPath)
            ?? throw ResourceErrors.Attach(
                new IOException(ResourceText.English("HostErrors.StagedFileOutput.PathHasNoParent", resolvedPath)),
                "HostErrors.StagedFileOutput.PathHasNoParent",
                resolvedPath);
        var temporaryPath = Path.Combine(directory, $".fcli-{Guid.NewGuid():N}.tmp");
        var stream = CreatePrivateFileStream(temporaryPath);
        return new StagedFileOutput(stream, resolvedPath, temporaryPath, overwrite, confirmOverwrite);
    }

    /// <summary>
    /// Flushes the output stream and atomically publishes a staged file to its final destination.
    /// When overwriting an existing file, preserves its existing security metadata and retains a recovery copy if replacement fails.
    /// </summary>
    /// <param name="cancellationToken">Cancels the final stream flush.</param>
    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        await Stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        if (_temporaryPath is null)
        {
            _committed = true;
            return;
        }

        await Stream.DisposeAsync().ConfigureAwait(false);
        if (!File.Exists(ResolvedPath))
        {
            try
            {
                File.Move(_temporaryPath, ResolvedPath, overwrite: false);
                _committed = true;
                return;
            }
            catch (IOException) when (File.Exists(ResolvedPath))
            {
                // A file appeared at the destination while staging was in progress.
            }
        }

        if (!_overwrite)
        {
            throw ResourceErrors.Attach(
                new BridgeClientException(ErrorCodes.Conflict, ResourceText.English("HostErrors.StagedFileOutput.FileAlreadyExists", ResolvedPath)),
                "HostErrors.StagedFileOutput.FileAlreadyExists",
                ResolvedPath);
        }

        if (!_confirmOverwrite)
        {
            throw ResourceErrors.Attach(
                new BridgeClientException(ErrorCodes.ConfirmationRequired, ResourceText.English("Cli.ConfirmationRequired")),
                "Cli.ConfirmationRequired");
        }

        var directory = Path.GetDirectoryName(ResolvedPath)!;
        var backupPath = Path.Combine(directory, $".fcli-{Guid.NewGuid():N}.bak");
        try
        {
            File.Replace(_temporaryPath, ResolvedPath, backupPath, ignoreMetadataErrors: false);
            _committed = true;
        }
        catch (Exception)
        {
            if (!File.Exists(ResolvedPath))
            {
                if (File.Exists(backupPath))
                {
                    _retainTemporaryFile = File.Exists(_temporaryPath);
                    throw ResourceErrors.Attach(
                        new IOException(ResourceText.English("HostErrors.StagedFileOutput.ReplacementFailedRetained", ResolvedPath, backupPath)),
                        "HostErrors.StagedFileOutput.ReplacementFailedRetained",
                        ResolvedPath,
                        backupPath);
                }

                if (File.Exists(_temporaryPath))
                {
                    _retainTemporaryFile = true;
                    throw ResourceErrors.Attach(
                        new IOException(ResourceText.English("HostErrors.StagedFileOutput.ReplacementFailedRetained", ResolvedPath, _temporaryPath)),
                        "HostErrors.StagedFileOutput.ReplacementFailedRetained",
                        ResolvedPath,
                        _temporaryPath);
                }
            }
            else
            {
                TryDelete(backupPath);
            }

            throw;
        }

        TryDelete(backupPath);
    }

    /// <summary>
    /// Closes the stream and deletes any uncommitted staging file without touching the destination.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            await Stream.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            if (!_committed && !_retainTemporaryFile && _temporaryPath is not null)
            {
                TryDelete(_temporaryPath);
            }
        }
    }

    internal static FileStream CreatePrivateFileStream(string path, FileOptions options = FileOptions.Asynchronous)
    {
        return UserFileSecurity.CreatePrivateFileStream(path, bufferSize: 64 * 1024, options: options, allowRead: true);
    }

    /// <summary>
    /// Opens a private, delete-on-close scratch file for validating streamed stdout exports before writing to stdout.
    /// </summary>
    internal static FileStream OpenPrivateScratch()
    {
        var path = Path.Combine(Path.GetTempPath(), $".fcli-scratch-{Guid.NewGuid():N}.tmp");
        return CreatePrivateFileStream(path, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
