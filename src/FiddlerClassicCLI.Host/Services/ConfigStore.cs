// Persists managed HTTP settings, credentials, and locale preference with current-user filesystem permissions.
using FiddlerClassicCLI.Localization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Services;

internal sealed partial class ConfigStore
{
    public const int MaximumNamedClients = 64;
    public const int MaximumClientNameLength = 64;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _configDirectory;

    public ConfigStore()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FiddlerClassicCLI"))
    {
    }

    internal ConfigStore(string configDirectory)
    {
        _configDirectory = configDirectory;
    }

    public string ConfigDirectory => _configDirectory;

    public string ConfigPath => Path.Combine(ConfigDirectory, "config.json");

    public string HostLaunchRecordPath => Path.Combine(ConfigDirectory, "bridge-host.json");

    /// <summary>
    /// Loads a usable configuration and fills additive defaults for older configuration files.
    /// </summary>
    public HostConfiguration GetOrCreate()
    {
        return ReadConsistently(static configuration => configuration);
    }

    /// <summary>Reads and projects configuration while holding the cross-process transaction lock.</summary>
    /// <typeparam name="T">The snapshot or metadata returned by the reader.</typeparam>
    /// <param name="read">A synchronous projection that must not await or mutate the configuration.</param>
    internal T ReadConsistently<T>(Func<HostConfiguration, T> read)
    {
        using (ConfigFileLock.Acquire(ConfigPath))
        {
            return read(GetOrCreateUnsafe());
        }
    }

    public HostConfiguration RotateToken()
    {
        using (ConfigFileLock.Acquire(ConfigPath))
        {
            var configuration = GetOrCreateUnsafe();
            configuration.HttpBearerToken = GenerateToken();
            configuration.HttpDefaultTokenCreatedAtUtc = DateTime.UtcNow.ToString("O");
            return SaveUnsafe(configuration);
        }
    }

    public AuthorizedClientSecret AuthorizeClient(string name)
    {
        using (ConfigFileLock.Acquire(ConfigPath))
        {
            var normalizedName = (name ?? string.Empty).Trim();
            if (normalizedName.Length is < 1 or > MaximumClientNameLength)
            {
                throw ResourceErrors.Attach(new HttpAdministrationException(
                    ErrorCodes.InvalidRequest,
                    ResourceText.English("HostErrors.ConfigStore.AuthorizeClient.ClientNameMustContainBetweenAnd", MaximumClientNameLength)), "HostErrors.ConfigStore.AuthorizeClient.ClientNameMustContainBetweenAnd", MaximumClientNameLength);
            }

            var configuration = GetOrCreateUnsafe();
            if (configuration.AuthorizedHttpClients.Count >= MaximumNamedClients)
            {
                throw ResourceErrors.Attach(new HttpAdministrationException(
                    ErrorCodes.Conflict,
                    ResourceText.English("HostErrors.ConfigStore.AuthorizeClient.AtMostNamedHTTPClientsMay", MaximumNamedClients)), "HostErrors.ConfigStore.AuthorizeClient.AtMostNamedHTTPClientsMay", MaximumNamedClients);
            }

            if (string.Equals(normalizedName, ResourceText.English("HostSettings.DefaultClientName"), StringComparison.OrdinalIgnoreCase)
                || configuration.AuthorizedHttpClients.Any(client =>
                    string.Equals(client.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
            {
                throw ResourceErrors.Attach(new HttpAdministrationException(
                    ErrorCodes.Conflict,
                    ResourceText.English("HostErrors.ConfigStore.AuthorizeClient.AnHTTPClientNamedAlreadyExists", normalizedName)), "HostErrors.ConfigStore.AuthorizeClient.AnHTTPClientNamedAlreadyExists", normalizedName);
            }

            var token = GenerateToken();
            var client = new AuthorizedHttpClientConfiguration
            {
                ClientId = Guid.NewGuid().ToString("N"),
                Name = normalizedName,
                TokenSha256 = HashToken(token),
                CreatedAtUtc = DateTime.UtcNow.ToString("O")
            };
            configuration.AuthorizedHttpClients.Add(client);
            SaveUnsafe(configuration);
            return new AuthorizedClientSecret(client, token);
        }
    }

    public DeauthorizedClient DeauthorizeClient(string clientId)
    {
        using (ConfigFileLock.Acquire(ConfigPath))
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw ResourceErrors.Attach(new HttpAdministrationException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.ConfigStore.DeauthorizeClient.ClientIDIsRequired")), "HostErrors.ConfigStore.DeauthorizeClient.ClientIDIsRequired");
            }

            var configuration = GetOrCreateUnsafe();
            if (string.Equals(clientId, HttpClientIds.Default, StringComparison.Ordinal))
            {
                configuration.HttpBearerToken = GenerateToken();
                configuration.HttpDefaultTokenCreatedAtUtc = DateTime.UtcNow.ToString("O");
                SaveUnsafe(configuration);
                return new DeauthorizedClient(HttpClientIds.Default, true);
            }

            var client = configuration.AuthorizedHttpClients.FirstOrDefault(candidate =>
                string.Equals(candidate.ClientId, clientId, StringComparison.Ordinal));
            if (client is null)
            {
                throw ResourceErrors.Attach(new HttpAdministrationException(
                    ErrorCodes.NotFound,
                    ResourceText.English("HostErrors.ConfigStore.DeauthorizeClient.AuthorizedHTTPClientWasNotFound", clientId)), "HostErrors.ConfigStore.DeauthorizeClient.AuthorizedHTTPClientWasNotFound", clientId);
            }

            configuration.AuthorizedHttpClients.Remove(client);
            SaveUnsafe(configuration);
            return new DeauthorizedClient(client.ClientId, false);
        }
    }

    internal HostConfiguration Save(HostConfiguration configuration)
    {
        using (ConfigFileLock.Acquire(ConfigPath))
        {
            return SaveUnsafe(configuration);
        }
    }

    internal static string GenerateToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    internal static string HashToken(string token)
    {
        return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    internal static void ValidatePort(int port)
    {
        if (port is < 1 or > 65535)
        {
            throw ResourceErrors.Attach(new HttpAdministrationException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.ConfigStore.ValidatePort.PortMustBeBetweenAnd")), "HostErrors.ConfigStore.ValidatePort.PortMustBeBetweenAnd");
        }
    }

    private HostConfiguration GetOrCreateUnsafe()
    {
        if (!File.Exists(ConfigPath))
        {
            return SaveUnsafe(CreateDefault());
        }

        using var document = JsonDocument.Parse(File.ReadAllText(ConfigPath));
        var existing = document.RootElement.Deserialize<HostConfiguration>(JsonOptions)
            ?? throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.ConfigStore.GetOrCreateUnsafe.TheFiddlerClassicCLIConfigurationIs")), "HostErrors.ConfigStore.GetOrCreateUnsafe.TheFiddlerClassicCLIConfigurationIs");
        var changed = false;
        if (document.RootElement.ValueKind == JsonValueKind.Object
            && !document.RootElement.TryGetProperty(nameof(HostConfiguration.Locale), out _))
        {
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, nameof(HostConfiguration.Locale), StringComparison.OrdinalIgnoreCase))
                {
                    if (property.Value.ValueKind == JsonValueKind.String)
                    {
                        existing.Locale = property.Value.GetString() ?? "system";
                    }

                    changed = true;
                    break;
                }
            }
        }

        changed |= Normalize(existing);
        // Preserve an explicit earlier preference without retaining the superseded field in new writes.
        if (!document.RootElement.TryGetProperty(nameof(HostConfiguration.HttpAuthenticationMode), out _)
            && document.RootElement.TryGetProperty("HttpRequireAuthentication", out var legacyAuthentication))
        {
            if (legacyAuthentication.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.ConfigStore.GetOrCreateUnsafe.TheFiddlerClassicCLIConfigurationIs")), "HostErrors.ConfigStore.GetOrCreateUnsafe.TheFiddlerClassicCLIConfigurationIs");
            }

            existing.HttpAuthenticationMode = legacyAuthentication.GetBoolean()
                ? HttpAuthenticationModes.Required : HttpAuthenticationModes.None;
            changed = true;
        }
        if (changed)
        {
            return SaveUnsafe(existing);
        }

        Validate(existing);
        return existing;
    }

    private HostConfiguration SaveUnsafe(HostConfiguration configuration)
    {
        Validate(configuration);
        UserFileSecurity.WriteAllTextAtomically(
            ConfigPath,
            JsonSerializer.Serialize(configuration, JsonOptions));
        return configuration;
    }

    private static HostConfiguration CreateDefault()
    {
        return new HostConfiguration
        {
            HttpBearerToken = GenerateToken(),
            HttpDefaultTokenCreatedAtUtc = DateTime.UtcNow.ToString("O")
        };
    }

    private static bool Normalize(HostConfiguration configuration)
    {
        var changed = false;
        if (string.IsNullOrWhiteSpace(configuration.HttpBearerToken))
        {
            configuration.HttpBearerToken = GenerateToken();
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(configuration.HttpDefaultTokenCreatedAtUtc))
        {
            configuration.HttpDefaultTokenCreatedAtUtc = DateTime.UtcNow.ToString("O");
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(configuration.HttpBindMode))
        {
            configuration.HttpBindMode = HttpBindModes.Loopback;
            changed = true;
        }

        if (configuration.AuthorizedHttpClients is null)
        {
            configuration.AuthorizedHttpClients = new List<AuthorizedHttpClientConfiguration>();
            changed = true;
        }

        var normalizedLocale = NormalizeLocaleOrDefault(configuration.Locale);
        if (!string.Equals(configuration.Locale, normalizedLocale, StringComparison.Ordinal))
        {
            configuration.Locale = normalizedLocale;
            changed = true;
        }

        return changed;
    }

    private static string NormalizeLocaleOrDefault(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "system";
        }

        var trimmed = value.Trim();
        if (string.Equals(trimmed, "system", StringComparison.OrdinalIgnoreCase))
        {
            return "system";
        }

        return LocaleCatalog.TryNormalizeSupportedLocale(trimmed) ?? "system";
    }

    private static void Validate(HostConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.HttpBearerToken))
        {
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.ConfigStore.Validate.TheDefaultHTTPBearerTokenIs")), "HostErrors.ConfigStore.Validate.TheDefaultHTTPBearerTokenIs");
        }

        ValidatePort(configuration.HttpPort);
        ValidateDaemonShutdown(configuration);
        HttpListenerSettings.Validate(configuration);
        if (configuration.AuthorizedHttpClients.Count > MaximumNamedClients)
        {
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.ConfigStore.Validate.TheHTTPClientListExceedsEntries", MaximumNamedClients)), "HostErrors.ConfigStore.Validate.TheHTTPClientListExceedsEntries", MaximumNamedClients);
        }

        var ids = new HashSet<string>(StringComparer.Ordinal) { HttpClientIds.Default };
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ResourceText.English("HostSettings.DefaultClientName") };
        foreach (var client in configuration.AuthorizedHttpClients)
        {
            if (client is null
                || string.IsNullOrWhiteSpace(client.ClientId)
                || !ids.Add(client.ClientId)
                || string.IsNullOrWhiteSpace(client.Name)
                || client.Name.Length > MaximumClientNameLength
                || !names.Add(client.Name)
                || !IsSha256Hash(client.TokenSha256))
            {
                throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.ConfigStore.Validate.TheAuthorizedHTTPClientConfigurationIs")), "HostErrors.ConfigStore.Validate.TheAuthorizedHTTPClientConfigurationIs");
            }
        }
    }

    private static bool IsSha256Hash(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        try
        {
            return Convert.FromBase64String(value).Length == 32;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

internal static class HttpClientIds
{
    public const string Default = "default";
}

internal sealed class HostConfiguration
{
    public string DaemonShutdownMode { get; set; } = DaemonShutdownModes.Never;
    public int DaemonIdleTimeoutMinutes { get; set; } = DaemonShutdownModes.DefaultIdleMinutes;
    public int HttpPort { get; set; } = 8877;
    public string HttpBearerToken { get; set; } = string.Empty;
    public string HttpDefaultTokenCreatedAtUtc { get; set; } = string.Empty;
    public bool HttpServiceEnabled { get; set; }
    public string HttpBindMode { get; set; } = HttpBindModes.Loopback;
    public string[] HttpBindAddresses { get; set; } = Array.Empty<string>();
    public string HttpStartupMode { get; set; } = HttpStartupModes.LastState;
    public string HttpAuthenticationMode { get; set; } = HttpAuthenticationModes.NonLoopback;
    public List<AuthorizedHttpClientConfiguration> AuthorizedHttpClients { get; set; } = new();
    public string Locale { get; set; } = "system";
}

internal sealed class AuthorizedHttpClientConfiguration
{
    public string ClientId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TokenSha256 { get; set; } = string.Empty;
    public string CreatedAtUtc { get; set; } = string.Empty;
}

internal sealed record AuthorizedClientSecret(AuthorizedHttpClientConfiguration Client, string Token);

internal sealed record DeauthorizedClient(string ClientId, bool DefaultTokenRotated);
