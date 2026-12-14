// Installs bridge artifacts and records the exact host executable used by the Fiddler UI.
using FiddlerClassicCLI.Localization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Services;

internal sealed class BridgeInstaller
{
    private readonly FiddlerEnvironment _environment;

    public BridgeInstaller(FiddlerEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// Installs the bridge, shared protocol assembly, and host launch record transactionally into
    /// the current user's Scripts and configuration directories, rolling back on partial failure.
    /// </summary>
    public IReadOnlyList<string> Install()
    {
        using var bridge = OpenBridgeFile(FiddlerEnvironment.BridgeAssemblyName);
        using var protocol = OpenBridgeFile(FiddlerEnvironment.ProtocolAssemblyName);
        var launchRecordJson = SerializeHostLaunchRecord();
        return InstallCore(bridge, protocol, launchRecordJson);
    }

    /// <summary>
    /// Stages all three artifacts first, publishes them with per-file backups, and rolls back
    /// previously published files if any publication boundary fails.
    /// </summary>
    /// <param name="bridge">The bridge assembly stream.</param>
    /// <param name="protocol">The shared protocol assembly stream.</param>
    /// <param name="launchRecordJson">The serialized host launch record JSON.</param>
    /// <param name="beforePublish">Optional test seam invoked before each destination is published.</param>
    internal IReadOnlyList<string> InstallCore(
        Stream bridge,
        Stream protocol,
        string launchRecordJson,
        Action<string>? beforePublish = null,
        Action<string>? afterPublish = null)
    {
        Directory.CreateDirectory(_environment.ScriptsDirectory);
        var launchRecordDirectory = Path.GetDirectoryName(_environment.HostLaunchRecordPath)!;
        UserFileSecurity.EnsureCurrentUserDirectory(launchRecordDirectory);

        var runId = Guid.NewGuid().ToString("N");
        var items = new[]
        {
            new StagedArtifact(_environment.BridgeDestinationPath, _environment.BridgeDestinationPath + ".new." + runId, _environment.BridgeDestinationPath + ".bak." + runId, RestrictToCurrentUser: false),
            new StagedArtifact(_environment.ProtocolDestinationPath, _environment.ProtocolDestinationPath + ".new." + runId, _environment.ProtocolDestinationPath + ".bak." + runId, RestrictToCurrentUser: false),
            new StagedArtifact(_environment.HostLaunchRecordPath, _environment.HostLaunchRecordPath + ".new." + runId, _environment.HostLaunchRecordPath + ".bak." + runId, RestrictToCurrentUser: true)
        };

        var published = new List<PublishedArtifact>(items.Length);
        var committed = false;
        try
        {
            StageStream(bridge, items[0].StagedPath);
            StageStream(protocol, items[1].StagedPath);
            StagePrivateText(launchRecordJson, items[2].StagedPath);

            foreach (var item in items)
            {
                beforePublish?.Invoke(item.Destination);
                PublishStagedFile(item, published, afterPublish);
            }

            committed = true;
            return items.Select(item => item.Destination).ToArray();
        }
        catch (Exception originalException)
        {
            var rollbackErrors = Rollback(published);
            if (rollbackErrors.Count > 0)
            {
                var combined = new List<Exception>(1 + rollbackErrors.Count) { originalException };
                combined.AddRange(rollbackErrors);
                throw ResourceErrors.Attach(
                    new AggregateException(ResourceText.English("HostErrors.BridgeInstaller.RollbackIncomplete"), combined),
                    "HostErrors.BridgeInstaller.RollbackIncomplete");
            }

            throw;
        }
        finally
        {
            foreach (var item in items)
            {
                DeleteQuietly(item.StagedPath);
                if (committed)
                {
                    DeleteQuietly(item.BackupPath);
                }
            }
        }
    }

    /// <summary>
    /// Removes installed bridge artifacts and Fiddler-generated shadow copies for the bridge assemblies.
    /// </summary>
    public IReadOnlyList<string> Uninstall()
    {
        var removed = new List<string>();
        var installedPaths = new[]
        {
            _environment.BridgeDestinationPath,
            _environment.ProtocolDestinationPath,
            _environment.HostLaunchRecordPath
        };
        foreach (var path in installedPaths)
        {
            if (!File.Exists(path))
            {
                continue;
            }

            File.Delete(path);
            removed.Add(path);
        }

        if (Directory.Exists(_environment.ScriptsDirectory))
        {
            foreach (var fileName in RequiredFiles())
            {
                foreach (var shadowPath in Directory.GetFiles(_environment.ScriptsDirectory, fileName + "~RF*.TMP"))
                {
                    try
                    {
                        if (File.Exists(shadowPath))
                        {
                            File.Delete(shadowPath);
                            removed.Add(shadowPath);
                        }
                    }
                    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                    {
                        // Fiddler may still lock historical shadow copies; keep uninstall resilient after primary removal.
                    }
                }
            }
        }

        return removed;
    }

    /// <summary>
    /// Opens embedded bridge bytes first, falling back to published files or a local build tree.
    /// </summary>
    /// <param name="fileName">The exact required assembly filename.</param>
    /// <returns>A source stream owned by the caller.</returns>
    internal static Stream OpenBridgeFile(string fileName)
    {
        if (!RequiredFiles().Contains(fileName, StringComparer.Ordinal))
        {
            throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("HostErrors.BridgeInstaller.OpenBridgeFile.UnknownBridgeArtifact"), nameof(fileName)), "HostErrors.BridgeInstaller.OpenBridgeFile.UnknownBridgeArtifact");
        }
        return DistributionAssets.TryOpenBridgeFile(fileName)
            ?? File.OpenRead(Path.Combine(FindSourceDirectory(), fileName));
    }

    /// <summary>
    /// Locates bridge artifacts in a published distribution or a local build tree.
    /// </summary>
    private static string FindSourceDirectory()
    {
        var publishedDirectory = Path.Combine(AppContext.BaseDirectory, "bridge");
        if (ContainsRequiredFiles(publishedDirectory))
        {
            return publishedDirectory;
        }

        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (!File.Exists(Path.Combine(directory.FullName, "FiddlerClassicCLI.slnx")))
            {
                continue;
            }

#if DEBUG
            var configurations = new[] { "Debug", "Release" };
#else
            var configurations = new[] { "Release", "Debug" };
#endif
            foreach (var configuration in configurations)
            {
                var candidate = Path.Combine(
                    directory.FullName,
                    "src",
                    "FiddlerClassicCLI.Bridge",
                    "bin",
                    configuration,
                    "net48");
                if (ContainsRequiredFiles(candidate))
                {
                    return candidate;
                }
            }
        }

        throw ResourceErrors.Attach(new FileNotFoundException(
            ResourceText.English("HostErrors.BridgeInstaller.FindSourceDirectory.BridgeArtifactsWereNotFoundUse")), "HostErrors.BridgeInstaller.FindSourceDirectory.BridgeArtifactsWereNotFoundUse");
    }

    private static bool ContainsRequiredFiles(string directory)
    {
        return RequiredFiles().All(fileName => File.Exists(Path.Combine(directory, fileName)));
    }

    private static string[] RequiredFiles()
    {
        return new[] { FiddlerEnvironment.BridgeAssemblyName, FiddlerEnvironment.ProtocolAssemblyName };
    }

    private static string SerializeHostLaunchRecord()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
        {
            throw ResourceErrors.Attach(new FileNotFoundException(ResourceText.English("HostErrors.BridgeInstaller.WriteHostLaunchRecord.TheCurrentFiddlerClassicCLIExecutable")), "HostErrors.BridgeInstaller.WriteHostLaunchRecord.TheCurrentFiddlerClassicCLIExecutable");
        }

        var assembly = Assembly.GetExecutingAssembly();
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "unknown";
        var record = new HostLaunchRecord
        {
            HostExecutablePath = Path.GetFullPath(executablePath),
            HostVersion = version
        };
        return JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>
    /// Stages one complete artifact and atomically replaces an existing assembly, including a loaded add-on.
    /// </summary>
    /// <param name="source">The artifact stream, read from its current position and left open for the caller.</param>
    /// <param name="destination">The target path in the Fiddler Scripts directory.</param>
    internal static void InstallFile(Stream source, string destination)
    {
        var runId = Guid.NewGuid().ToString("N");
        var stagedPath = destination + ".new." + runId;
        var backupPath = destination + ".bak." + runId;
        var committed = false;
        try
        {
            StageStream(source, stagedPath);
            _ = PublishToDestination(stagedPath, destination, backupPath);
            committed = true;
        }
        finally
        {
            DeleteQuietly(stagedPath);
            if (committed)
            {
                DeleteQuietly(backupPath);
            }
        }
    }

    private static void StageStream(Stream source, string stagedPath)
    {
        using var output = new FileStream(stagedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        source.CopyTo(output);
    }

    private static void StagePrivateText(string contents, string stagedPath)
    {
        using var output = StagedFileOutput.CreatePrivateFileStream(stagedPath);
        using var writer = new StreamWriter(output, new UTF8Encoding(false));
        writer.Write(contents);
    }

    private static void PublishStagedFile(
        StagedArtifact item,
        List<PublishedArtifact> published,
        Action<string>? afterPublish)
    {
        var hadOriginal = PublishToDestination(item.StagedPath, item.Destination, item.BackupPath);
        // Record filesystem publication before post-publish ACL hardening so any later failure rolls back this file too.
        published.Add(new PublishedArtifact(item, hadOriginal));

        if (item.RestrictToCurrentUser)
        {
            UserFileSecurity.ApplyCurrentUserFileAcl(item.Destination);
        }

        afterPublish?.Invoke(item.Destination);
    }

    private static bool PublishToDestination(string stagedPath, string destination, string backupPath)
    {
        if (File.Exists(destination))
        {
            ReplaceWithRecovery(stagedPath, destination, backupPath);
            return true;
        }

        try
        {
            File.Move(stagedPath, destination);
            return false;
        }
        catch (IOException) when (File.Exists(destination))
        {
            ReplaceWithRecovery(stagedPath, destination, backupPath);
            return true;
        }
    }

    private static void ReplaceWithRecovery(string stagedPath, string destination, string backupPath)
    {
        try
        {
            File.Replace(stagedPath, destination, backupPath, ignoreMetadataErrors: true);
        }
        catch (Exception original)
        {
            // ReplaceFileW can move the original to backupPath before failing; recover if possible,
            // and propagate both failures with the retained backup path if restoration also fails.
            if (!File.Exists(destination) && File.Exists(backupPath))
            {
                try
                {
                    File.Move(backupPath, destination);
                }
                catch (Exception restoreError) when (restoreError is IOException or UnauthorizedAccessException)
                {
                    throw ResourceErrors.Attach(
                        new AggregateException(
                            ResourceText.English("HostErrors.BridgeInstaller.ReplacementRecoveryFailed", destination, backupPath),
                            original,
                            restoreError),
                        "HostErrors.BridgeInstaller.ReplacementRecoveryFailed",
                        destination,
                        backupPath);
                }
            }

            throw;
        }
    }

    private static List<Exception> Rollback(List<PublishedArtifact> published)
    {
        var errors = new List<Exception>();
        for (var index = published.Count - 1; index >= 0; index--)
        {
            var entry = published[index];
            try
            {
                if (entry.HadOriginal)
                {
                    if (!File.Exists(entry.Artifact.BackupPath))
                    {
                        errors.Add(new FileNotFoundException(
                            $"Expected rollback backup '{entry.Artifact.BackupPath}' for '{entry.Artifact.Destination}' was missing.",
                            entry.Artifact.BackupPath));
                        continue;
                    }

                    if (File.Exists(entry.Artifact.Destination))
                    {
                        File.Replace(entry.Artifact.BackupPath, entry.Artifact.Destination, destinationBackupFileName: null, ignoreMetadataErrors: true);
                    }
                    else
                    {
                        File.Move(entry.Artifact.BackupPath, entry.Artifact.Destination);
                    }

                    if (entry.Artifact.RestrictToCurrentUser)
                    {
                        UserFileSecurity.ApplyCurrentUserFileAcl(entry.Artifact.Destination);
                    }
                }
                else if (File.Exists(entry.Artifact.Destination))
                {
                    File.Delete(entry.Artifact.Destination);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Keep any un-restored backup on disk for manual recovery and report the rollback failure.
                errors.Add(exception);
            }
        }

        return errors;
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private sealed record StagedArtifact(string Destination, string StagedPath, string BackupPath, bool RestrictToCurrentUser);

    private sealed record PublishedArtifact(StagedArtifact Artifact, bool HadOriginal);
}
