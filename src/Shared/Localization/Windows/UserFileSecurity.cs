// Shares current-user atomic writes between the host and the .NET Framework extension.
#if !NETFRAMEWORK
using System.Runtime.Versioning;
#endif
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace FiddlerClassicCLI.Localization;

internal static class UserFileSecurity
{
    /// <summary>Creates or hardens an application-owned directory so only the current Windows user has access.</summary>
    /// <param name="directory">The directory path to create or restrict.</param>
    internal static string EnsureCurrentUserDirectory(string directory)
    {
#if NETFRAMEWORK
        var security = CreateCurrentUserDirectorySecurity();
        Directory.CreateDirectory(directory, security);
        new DirectoryInfo(directory).SetAccessControl(security);
#else
        if (OperatingSystem.IsWindows())
        {
            var security = CreateCurrentUserDirectorySecurity();
            FileSystemAclExtensions.CreateDirectory(security, directory);
            new DirectoryInfo(directory).SetAccessControl(security);
        }
        else
        {
            Directory.CreateDirectory(directory);
        }
#endif
        return directory;
    }

    /// <summary>Stages a complete private file, then atomically replaces the destination.</summary>
    /// <param name="path">An application-owned file path.</param>
    /// <param name="contents">Complete UTF-8 contents, written without a BOM.</param>
    internal static void WriteAllTextAtomically(string path, string contents)
    {
        var directory = Path.GetDirectoryName(path) ?? throw ResourceErrors.Attach(
            new ArgumentException(ResourceText.English("Locale.PathHasNoParent"), nameof(path)), "Locale.PathHasNoParent");
        EnsureCurrentUserDirectory(directory);
        var temporaryPath = path + ".tmp." + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream = CreatePrivateFileStream(temporaryPath, bufferSize: 4096, options: FileOptions.None, allowRead: false))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(contents);
            }
#if NETFRAMEWORK
            if (File.Exists(path)) File.Replace(temporaryPath, path, null);
            else
            {
                try { File.Move(temporaryPath, path); }
                catch (IOException) when (File.Exists(path))
                {
                    // Another process may have published its first preference after our existence check.
                    File.Replace(temporaryPath, path, null);
                }
            }
#else
            File.Move(temporaryPath, path, overwrite: true);
#endif
            // Windows replacement can preserve destination DACLs, so re-assert the private ACL after publish.
            ApplyCurrentUserFileAcl(path);
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// Creates a new exclusive file with a current-user-only Windows ACL applied atomically at creation time,
    /// without altering the parent directory's ACL.
    /// </summary>
    /// <param name="path">The new file path to create.</param>
    /// <param name="bufferSize">The stream buffer size in bytes.</param>
    /// <param name="options">Optional file stream flags such as <see cref="FileOptions.Asynchronous"/> or <see cref="FileOptions.DeleteOnClose"/>.</param>
    /// <param name="allowRead">Whether non-Windows callers require read+write access in addition to write access.</param>
    internal static FileStream CreatePrivateFileStream(
        string path,
        int bufferSize = 4096,
        FileOptions options = FileOptions.None,
        bool allowRead = false)
    {
#if NETFRAMEWORK
        var security = CreateCurrentUserFileSecurity();
        return new FileStream(
            path,
            FileMode.CreateNew,
            FileSystemRights.FullControl,
            FileShare.None,
            bufferSize,
            options,
            security);
#else
        if (OperatingSystem.IsWindows())
        {
            var security = CreateCurrentUserFileSecurity();
            return new FileInfo(path).Create(
                FileMode.CreateNew,
                FileSystemRights.Write | FileSystemRights.Read | FileSystemRights.Delete | FileSystemRights.ReadPermissions | FileSystemRights.ChangePermissions,
                FileShare.None,
                bufferSize,
                options,
                security);
        }

        return new FileStream(
            path,
            FileMode.CreateNew,
            allowRead ? FileAccess.ReadWrite : FileAccess.Write,
            FileShare.None,
            bufferSize,
            options);
#endif
    }

    /// <summary>Restricts an application-owned file to the current Windows user.</summary>
    /// <param name="path">The file path to harden.</param>
    internal static void ApplyCurrentUserFileAcl(string path)
    {
#if !NETFRAMEWORK
        if (!OperatingSystem.IsWindows()) return;
#endif
        new FileInfo(path).SetAccessControl(CreateCurrentUserFileSecurity());
    }

#if !NETFRAMEWORK
    [SupportedOSPlatform("windows")]
#endif
    private static FileSecurity CreateCurrentUserFileSecurity()
    {
        var identity = GetCurrentUserSid();
        var security = new FileSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(identity, FileSystemRights.FullControl, AccessControlType.Allow));
        return security;
    }

#if !NETFRAMEWORK
    [SupportedOSPlatform("windows")]
#endif
    private static DirectorySecurity CreateCurrentUserDirectorySecurity()
    {
        var identity = GetCurrentUserSid();
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(identity, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        return security;
    }

#if !NETFRAMEWORK
    [SupportedOSPlatform("windows")]
#endif
    private static SecurityIdentifier GetCurrentUserSid()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User ?? throw ResourceErrors.Attach(
            new InvalidOperationException(ResourceText.English("Locale.UserSidUnavailable")), "Locale.UserSidUnavailable");
    }
}
