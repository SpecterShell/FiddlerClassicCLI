// Verifies private same-volume staging, distinguishable ACL preservation, and failed-replacement recovery.
using System.Security.AccessControl;
using System.Security.Principal;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed class StagedFilePublisherTests
{
    private const string ExistsKey = "BridgeErrors.BridgeDispatcher.SaveSessions.ArchiveAlreadyExists";
    private const string ConfirmKey = "BridgeErrors.BridgeDispatcher.SaveSessions.OverwritingAnExistingArchiveRequiresExplicit";

    [Fact]
    public void PublishesNewStagedFileToDestinationAndRemovesStagingWorkspace()
    {
        var directory = CreateTempDirectory();
        try
        {
            var destination = Path.Combine(directory, "capture.saz");
            string stagingDirectory;
            using (var staging = StagedFilePublisher.CreateStagingWorkspace(destination, ".saz"))
            {
                stagingDirectory = staging.StagingDirectory;
                File.WriteAllText(staging.StagedPath, "new-archive");
                StagedFilePublisher.Publish(staging, destination, overwrite: false, confirmOverwrite: false, ExistsKey, ConfirmKey);
                Assert.False(staging.RetainStagedArtifacts);
            }

            Assert.False(Directory.Exists(stagingDirectory));
            Assert.Equal("new-archive", File.ReadAllText(destination));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RefusesOverwriteAndPreservesExistingDestination()
    {
        var directory = CreateTempDirectory();
        try
        {
            var destination = Path.Combine(directory, "capture.saz");
            File.WriteAllText(destination, "original-archive");
            using (var staging = StagedFilePublisher.CreateStagingWorkspace(destination, ".saz"))
            {
                File.WriteAllText(staging.StagedPath, "staged-replacement");
                var error = Assert.Throws<BridgeOperationException>(() =>
                    StagedFilePublisher.Publish(staging, destination, overwrite: false, confirmOverwrite: false, ExistsKey, ConfirmKey));

                Assert.Equal(ErrorCodes.Conflict, error.Code);
                Assert.Equal("original-archive", File.ReadAllText(destination));
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RequiresConfirmationBeforeReplacingExistingDestination()
    {
        var directory = CreateTempDirectory();
        try
        {
            var destination = Path.Combine(directory, "capture.saz");
            File.WriteAllText(destination, "original-archive");
            using (var staging = StagedFilePublisher.CreateStagingWorkspace(destination, ".saz"))
            {
                File.WriteAllText(staging.StagedPath, "staged-replacement");
                var error = Assert.Throws<BridgeOperationException>(() =>
                    StagedFilePublisher.Publish(staging, destination, overwrite: true, confirmOverwrite: false, ExistsKey, ConfirmKey));

                Assert.Equal(ErrorCodes.ConfirmationRequired, error.Code);
                Assert.Equal("original-archive", File.ReadAllText(destination));
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void StagesInPrivateDirectoryBeforeWriteAndPreservesDistinguishableDestinationAclOnOverwrite()
    {
        var directory = CreateTempDirectory();
        try
        {
            var destination = Path.Combine(directory, "capture.saz");
            File.WriteAllText(destination, "original-archive");
            using var current = WindowsIdentity.GetCurrent();
            var userSid = current.User!;
            var usersSid = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);

            // Give the destination a distinguishable protected DACL (current user + read-only BuiltinUsers).
            var distinguishable = new FileSecurity();
            distinguishable.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            distinguishable.AddAccessRule(new FileSystemAccessRule(userSid, FileSystemRights.FullControl, AccessControlType.Allow));
            distinguishable.AddAccessRule(new FileSystemAccessRule(usersSid, FileSystemRights.ReadData, AccessControlType.Allow));
            new FileInfo(destination).SetAccessControl(distinguishable);

            using (var staging = StagedFilePublisher.CreateStagingWorkspace(destination, ".saz"))
            {
                // Verify the staging directory is restricted strictly to the current user BEFORE any native write.
                var stageDirAcl = new DirectoryInfo(staging.StagingDirectory).GetAccessControl();
                Assert.True(stageDirAcl.AreAccessRulesProtected);
                var stageDirRules = stageDirAcl.GetAccessRules(true, true, typeof(SecurityIdentifier))
                    .Cast<FileSystemAccessRule>().ToArray();
                Assert.All(stageDirRules, rule => Assert.Equal(userSid, rule.IdentityReference));
                Assert.DoesNotContain(stageDirRules, rule => rule.IdentityReference.Equals(usersSid));

                File.WriteAllText(staging.StagedPath, "confirmed-replacement");
                StagedFilePublisher.Publish(staging, destination, overwrite: true, confirmOverwrite: true, ExistsKey, ConfirmKey);
                Assert.False(staging.RetainStagedArtifacts);
            }

            Assert.Equal("confirmed-replacement", File.ReadAllText(destination));
            var finalAcl = new FileInfo(destination).GetAccessControl();
            Assert.True(finalAcl.AreAccessRulesProtected);
            var finalRules = finalAcl.GetAccessRules(true, true, typeof(SecurityIdentifier))
                .Cast<FileSystemAccessRule>().ToArray();
            Assert.Contains(finalRules, rule => rule.IdentityReference.Equals(userSid));
            Assert.Contains(finalRules, rule => rule.IdentityReference.Equals(usersSid));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FailedReplacementAfterDestinationRemovalRetainsRecoverableCopy()
    {
        var directory = CreateTempDirectory();
        try
        {
            var destination = Path.Combine(directory, "capture.saz");
            File.WriteAllText(destination, "original-archive");
            string stagingDirectory;
            string backupPath;
            using (var staging = StagedFilePublisher.CreateStagingWorkspace(destination, ".saz"))
            {
                stagingDirectory = staging.StagingDirectory;
                File.WriteAllText(staging.StagedPath, "new-archive");

                // Simulate Windows error 1177 (ERROR_UNABLE_TO_MOVE_REPLACEMENT_2) where the destination
                // was moved to the backup file and moving the replacement into place failed.
                var error = Assert.Throws<BridgeOperationException>(() =>
                    StagedFilePublisher.Publish(
                        staging,
                        destination,
                        overwrite: true,
                        confirmOverwrite: true,
                        ExistsKey,
                        ConfirmKey,
                        replaceFile: (source, dest, backup) =>
                        {
                            File.Move(dest, backup);
                            throw new IOException("Simulated ERROR_UNABLE_TO_MOVE_REPLACEMENT_2 (1177)");
                        }));

                Assert.Equal(ErrorCodes.Internal, error.Code);
                Assert.True(staging.RetainStagedArtifacts);
                backupPath = Path.Combine(staging.StagingDirectory, "backup.bak");
                Assert.Contains(backupPath, error.Message);
            }

            Assert.True(Directory.Exists(stagingDirectory));
            Assert.True(File.Exists(backupPath));
            Assert.Equal("original-archive", File.ReadAllText(backupPath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fiddler-staged-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
