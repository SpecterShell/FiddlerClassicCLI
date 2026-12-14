// Stages archive and rule-set files inside a private same-volume directory and publishes them atomically.
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed class StagedFileWorkspace : IDisposable
{
    private bool _disposed;

    internal StagedFileWorkspace(string stagingDirectory, string stagedPath)
    {
        StagingDirectory = stagingDirectory;
        StagedPath = stagedPath;
    }

    public string StagingDirectory { get; }
    public string StagedPath { get; }
    public bool RetainStagedArtifacts { get; internal set; }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (RetainStagedArtifacts)
        {
            return;
        }

        try
        {
            if (File.Exists(StagedPath))
            {
                File.Delete(StagedPath);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        try
        {
            if (Directory.Exists(StagingDirectory))
            {
                Directory.Delete(StagingDirectory, recursive: true);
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

internal static class StagedFilePublisher
{
    /// <summary>
    /// Creates a short, private, current-user-only staging directory on the destination volume before native writers create any file.
    /// </summary>
    /// <param name="destinationPath">The validated absolute destination path.</param>
    /// <param name="extension">The required file extension including its leading dot (for example, <c>.saz</c>).</param>
    public static StagedFileWorkspace CreateStagingWorkspace(string destinationPath, string extension)
    {
        var directory = Path.GetDirectoryName(destinationPath)
            ?? throw new ArgumentException("Destination path must include a directory.", nameof(destinationPath));
        var stagingDirectory = UserFileSecurity.EnsureCurrentUserDirectory(
            Path.Combine(directory, $".fcli-{Guid.NewGuid():N}"));
        var stagedPath = Path.Combine(stagingDirectory, "stage" + extension);
        return new StagedFileWorkspace(stagingDirectory, stagedPath);
    }

    /// <summary>
    /// Publishes a completed staged file to its destination without deleting an existing file before write success,
    /// preserving destination security metadata and retaining a recoverable copy if OS replacement fails mid-swap.
    /// </summary>
    /// <param name="workspace">The private staging workspace containing the newly written file.</param>
    /// <param name="destinationPath">The destination archive or rule-set path.</param>
    /// <param name="overwrite">Whether replacing an existing file was requested.</param>
    /// <param name="confirmOverwrite">Whether replacing an existing file was explicitly confirmed.</param>
    /// <param name="existsResourceKey">The resource key used when the destination exists and overwrite was not requested.</param>
    /// <param name="confirmResourceKey">The resource key used when overwrite was requested without confirmation.</param>
    public static void Publish(
        StagedFileWorkspace workspace,
        string destinationPath,
        bool overwrite,
        bool confirmOverwrite,
        string existsResourceKey,
        string confirmResourceKey)
    {
        Publish(
            workspace,
            destinationPath,
            overwrite,
            confirmOverwrite,
            existsResourceKey,
            confirmResourceKey,
            replaceFile: static (source, destination, backup) =>
                File.Replace(source, destination, backup, ignoreMetadataErrors: false));
    }

    internal static void Publish(
        StagedFileWorkspace workspace,
        string destinationPath,
        bool overwrite,
        bool confirmOverwrite,
        string existsResourceKey,
        string confirmResourceKey,
        Action<string, string, string> replaceFile)
    {
        var stagedPath = workspace.StagedPath;
        UserFileSecurity.ApplyCurrentUserFileAcl(stagedPath);

        if (!File.Exists(destinationPath))
        {
            try
            {
                File.Move(stagedPath, destinationPath);
                return;
            }
            catch (IOException) when (File.Exists(destinationPath))
            {
                // A file appeared at the destination while Fiddler was writing the staged copy.
            }
        }

        if (!overwrite)
        {
            throw ResourceErrors.Attach(
                new BridgeOperationException(ErrorCodes.Conflict, ResourceText.English(existsResourceKey, destinationPath)),
                existsResourceKey,
                destinationPath);
        }

        if (!confirmOverwrite)
        {
            throw ResourceErrors.Attach(
                new BridgeOperationException(ErrorCodes.ConfirmationRequired, ResourceText.English(confirmResourceKey)),
                confirmResourceKey);
        }

        // Keep the backup inside the private staging directory on the same volume.
        var backupPath = Path.Combine(workspace.StagingDirectory, "backup.bak");
        try
        {
            replaceFile(stagedPath, destinationPath, backupPath);
        }
        catch (Exception)
        {
            // If ReplaceFile removed the original destination without installing the staged file (for example,
            // Windows ERROR_UNABLE_TO_MOVE_REPLACEMENT_2 / 1177), retain the private recovery workspace.
            if (!File.Exists(destinationPath))
            {
                if (File.Exists(backupPath))
                {
                    workspace.RetainStagedArtifacts = true;
                    throw ResourceErrors.Attach(
                        new BridgeOperationException(
                            ErrorCodes.Internal,
                            ResourceText.English("BridgeErrors.StagedFilePublisher.ReplacementFailedRetained", destinationPath, backupPath)),
                        "BridgeErrors.StagedFilePublisher.ReplacementFailedRetained",
                        destinationPath,
                        backupPath);
                }

                if (File.Exists(stagedPath))
                {
                    workspace.RetainStagedArtifacts = true;
                    throw ResourceErrors.Attach(
                        new BridgeOperationException(
                            ErrorCodes.Internal,
                            ResourceText.English("BridgeErrors.StagedFilePublisher.ReplacementFailedRetained", destinationPath, stagedPath)),
                        "BridgeErrors.StagedFilePublisher.ReplacementFailedRetained",
                        destinationPath,
                        stagedPath);
                }
            }

            throw;
        }
    }
}
