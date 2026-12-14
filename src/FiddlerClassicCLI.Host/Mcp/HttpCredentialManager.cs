// Authenticates default and named HTTP clients without retaining supplied bearer tokens.
using System.Buffers;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Windows.Win32;
using System.Text;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Localization;
using Microsoft.Win32.SafeHandles;

namespace FiddlerClassicCLI.Host.Mcp;

internal interface IHttpCredentialProvider
{
    HttpClientIdentity? Authenticate(string? authorization);
}

internal sealed record HttpClientIdentity(string ClientId, string Name);

internal sealed class HttpCredentialManager : IHttpCredentialProvider
{
    private const string BearerPrefix = "Bearer ";
    private const int StackTokenByteLimit = 256;
    private readonly ConfigStore _configStore;
    private readonly ConcurrentDictionary<string, DateTime> _lastSeen = new(StringComparer.Ordinal);
    private readonly object _sync = new();
    private FileIdentityStamp _loadedStamp;
    private CredentialSnapshot? _snapshot;

    public HttpCredentialManager(ConfigStore configStore)
    {
        _configStore = configStore;
    }

    public HttpClientIdentity? Authenticate(string? authorization)
    {
        if (authorization is null || !authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization.AsSpan(BearerPrefix.Length);
        if (token.Length == 0)
        {
            return null;
        }

        Span<byte> suppliedHash = stackalloc byte[SHA256.HashSizeInBytes];
        HashToken(token, suppliedHash);
        foreach (var credential in GetSnapshot().Credentials)
        {
            if (credential.TokenHash.Length == suppliedHash.Length
                && CryptographicOperations.FixedTimeEquals(credential.TokenHash, suppliedHash))
            {
                _lastSeen[credential.Identity.ClientId] = DateTime.UtcNow;
                return credential.Identity;
            }
        }

        return null;
    }

    public DateTime? GetLastSeen(string clientId)
    {
        return _lastSeen.TryGetValue(clientId, out var value) ? value : null;
    }

    public void Reload()
    {
        lock (_sync)
        {
            _snapshot = null;
            _loadedStamp = default;
        }
    }

    private CredentialSnapshot GetSnapshot()
    {
        var currentStamp = ReadFileStamp(_configStore.ConfigPath);
        lock (_sync)
        {
            if (_snapshot is not null && currentStamp.Exists && currentStamp == _loadedStamp)
            {
                return _snapshot;
            }

            _snapshot = _configStore.ReadConsistently(configuration =>
            {
                var activeIds = new HashSet<string>(StringComparer.Ordinal) { HttpClientIds.Default };
                var credentials = new List<Credential>
                {
                    new(
                        new HttpClientIdentity(HttpClientIds.Default, ResourceText.English("HostSettings.DefaultClientName")),
                        HashTokenToArray(configuration.HttpBearerToken.AsSpan()))
                };
                foreach (var client in configuration.AuthorizedHttpClients)
                {
                    try
                    {
                        activeIds.Add(client.ClientId);
                        credentials.Add(new Credential(
                            new HttpClientIdentity(client.ClientId, client.Name),
                            Convert.FromBase64String(client.TokenSha256)));
                    }
                    catch (FormatException)
                    {
                        // Configuration validation reports malformed hashes to administrative callers.
                    }
                }

                // Prune removed client IDs from cached timestamps (in-flight auth against a prior snapshot
                // can still record a timestamp for that request, which is cleaned on subsequent reloads).
                foreach (var key in _lastSeen.Keys)
                {
                    if (!activeIds.Contains(key))
                    {
                        _lastSeen.TryRemove(key, out _);
                    }
                }

                // Capture identity, length, and write time from one file handle while holding the config lock.
                _loadedStamp = ReadFileStamp(_configStore.ConfigPath);
                return new CredentialSnapshot(credentials);
            });
            return _snapshot;
        }
    }

    internal static void HashToken(ReadOnlySpan<char> token, Span<byte> destination)
    {
        var maxBytes = Encoding.UTF8.GetMaxByteCount(token.Length);
        if (maxBytes <= StackTokenByteLimit)
        {
            Span<byte> stackBuffer = stackalloc byte[StackTokenByteLimit];
            try
            {
                var written = Encoding.UTF8.GetBytes(token, stackBuffer);
                SHA256.HashData(stackBuffer[..written], destination);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(stackBuffer);
            }

            return;
        }

        var rented = ArrayPool<byte>.Shared.Rent(maxBytes);
        try
        {
            var written = Encoding.UTF8.GetBytes(token, rented);
            SHA256.HashData(rented.AsSpan(0, written), destination);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(rented);
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    private static byte[] HashTokenToArray(ReadOnlySpan<char> token)
    {
        var hash = new byte[SHA256.HashSizeInBytes];
        HashToken(token, hash);
        return hash;
    }

    private static FileIdentityStamp ReadFileStamp(string path)
    {
        try
        {
            using var handle = File.OpenHandle(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600) && PInvoke.GetFileInformationByHandle(handle, out var info))
            {
                var length = ((long)info.nFileSizeHigh << 32) | info.nFileSizeLow;
                var writeTicks = ((long)(uint)info.ftLastWriteTime.dwHighDateTime << 32) | (uint)info.ftLastWriteTime.dwLowDateTime;
                return new FileIdentityStamp(
                    Exists: true,
                    VolumeSerialNumber: info.dwVolumeSerialNumber,
                    FileIndexHigh: info.nFileIndexHigh,
                    FileIndexLow: info.nFileIndexLow,
                    Length: length,
                    LastWriteTimeRaw: writeTicks);
            }

            var fileInfo = new FileInfo(path);
            return new FileIdentityStamp(
                Exists: fileInfo.Exists,
                VolumeSerialNumber: 0,
                FileIndexHigh: 0,
                FileIndexLow: 0,
                Length: fileInfo.Exists ? fileInfo.Length : 0,
                LastWriteTimeRaw: fileInfo.Exists ? fileInfo.LastWriteTimeUtc.Ticks : 0);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return default;
        }
    }

    private readonly record struct FileIdentityStamp(
        bool Exists,
        uint VolumeSerialNumber,
        uint FileIndexHigh,
        uint FileIndexLow,
        long Length,
        long LastWriteTimeRaw);

    private sealed record Credential(HttpClientIdentity Identity, byte[] TokenHash);

    private sealed record CredentialSnapshot(IReadOnlyList<Credential> Credentials);
}

internal sealed class SingleTokenCredentialProvider : IHttpCredentialProvider
{
    private readonly byte[] _expectedHash;

    public SingleTokenCredentialProvider(string token)
    {
        _expectedHash = new byte[SHA256.HashSizeInBytes];
        HttpCredentialManager.HashToken(token.AsSpan(), _expectedHash);
    }

    public HttpClientIdentity? Authenticate(string? authorization)
    {
        const string prefix = "Bearer ";
        if (authorization is null || !authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization.AsSpan(prefix.Length);
        if (token.Length == 0)
        {
            return null;
        }

        Span<byte> suppliedHash = stackalloc byte[SHA256.HashSizeInBytes];
        HttpCredentialManager.HashToken(token, suppliedHash);
        return CryptographicOperations.FixedTimeEquals(_expectedHash, suppliedHash)
            ? new HttpClientIdentity(HttpClientIds.Default, ResourceText.English("HostSettings.DefaultClientName"))
            : null;
    }
}
