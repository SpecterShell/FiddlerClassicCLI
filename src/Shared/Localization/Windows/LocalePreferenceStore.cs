// Reads and updates the application-language preference inside the shared current-user config.json file.
using System.Text;
#if NETFRAMEWORK
using System.Web.Script.Serialization;
#else
using System.Text.Json;
using System.Text.Json.Nodes;
#endif

namespace FiddlerClassicCLI.Localization;

internal sealed class LocalePreferenceStore
{
    internal const int MaxConfigBytes = 256 * 1024;
    private const string LocalePropertyName = "Locale";

#if !NETFRAMEWORK
    private static readonly JsonSerializerOptions WriteJsonOptions = new() { WriteIndented = true };
#endif

    internal LocalePreferenceStore(string? directory = null)
    {
        Path = System.IO.Path.Combine(directory ?? System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FiddlerClassicCLI"), "config.json");
    }

    internal string Path { get; }

    /// <summary>
    /// Reads the saved locale preference from config.json without modifying the file.
    /// Returns "system" when the file is missing, oversized, unreadable, malformed, or omits a valid Locale string.
    /// </summary>
    internal string Read()
    {
        try
        {
            var text = ReadBoundedUtf8OrNull(Path, throwOnOversized: false);
            if (text is null)
            {
                return "system";
            }

            var rawLocale = ExtractLocaleString(text);
            if (rawLocale is null)
            {
                return "system";
            }

            return LocaleSelection.NormalizePreference(rawLocale.Trim());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException
#if NETFRAMEWORK
            or InvalidOperationException
#else
            or JsonException
#endif
            )
        {
            return "system";
        }
    }

    /// <summary>
    /// Validates the preference, acquires the shared cross-process config.json lock, and atomically updates
    /// the Locale property while preserving all other configuration fields.
    /// </summary>
    /// <param name="preference">A supported locale code or "system".</param>
    internal void Save(string preference)
    {
        var normalized = LocaleSelection.NormalizePreference(preference);
        using (ConfigFileLock.Acquire(Path))
        {
            const int maxAttempts = 4;
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    var existingText = ReadExistingForUpdate();
                    var updatedJson = UpsertLocaleProperty(existingText, normalized);
                    UserFileSecurity.WriteAllTextAtomically(Path, updatedJson);
                    return;
                }
                catch (Exception exception) when (attempt < maxAttempts
                    && exception is IOException or UnauthorizedAccessException)
                {
                    Thread.Sleep(attempt * 15);
                }
            }
        }
    }

    private string? ReadExistingForUpdate()
    {
        try
        {
            return ReadBoundedUtf8OrNull(Path, throwOnOversized: true);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (DecoderFallbackException exception)
        {
            throw CreateCorruptConfigException(exception);
        }
    }

    private static string? ReadBoundedUtf8OrNull(string path, bool throwOnOversized)
    {
        // Atomic replacement stays available while in-place writes cannot invalidate the size bound.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (stream.Length > MaxConfigBytes)
        {
            if (throwOnOversized)
            {
                throw CreateCorruptConfigException();
            }

            return null;
        }

        var buffer = new byte[MaxConfigBytes + 1];
        var total = 0;
        while (true)
        {
            var read = stream.Read(buffer, total, buffer.Length - total);
            if (read <= 0)
            {
                break;
            }

            total += read;
            if (total > MaxConfigBytes)
            {
                if (throwOnOversized)
                {
                    throw CreateCorruptConfigException();
                }

                return null;
            }
        }

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
            .GetString(buffer, 0, total)
            .TrimStart('\uFEFF');
    }

    private static string? ExtractLocaleString(string json)
    {
#if NETFRAMEWORK
        var serializer = new JavaScriptSerializer();
        if (serializer.DeserializeObject(json) is not IDictionary<string, object> root)
        {
            return null;
        }

        if (root.TryGetValue(LocalePropertyName, out var exact))
        {
            return exact as string;
        }

        foreach (var pair in root)
        {
            if (string.Equals(pair.Key, LocalePropertyName, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value as string;
            }
        }

        return null;
#else
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (document.RootElement.TryGetProperty(LocalePropertyName, out var exact))
        {
            return exact.ValueKind == JsonValueKind.String ? exact.GetString() : null;
        }

        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (string.Equals(property.Name, LocalePropertyName, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : null;
            }
        }

        return null;
#endif
    }

    private static string UpsertLocaleProperty(string? existingJson, string normalizedLocale)
    {
#if NETFRAMEWORK
        var serializer = new JavaScriptSerializer();
        Dictionary<string, object> root;
        if (existingJson is null)
        {
            root = new Dictionary<string, object>(StringComparer.Ordinal);
        }
        else
        {
            object? parsed;
            try
            {
                parsed = serializer.DeserializeObject(existingJson);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                throw CreateCorruptConfigException(exception);
            }

            if (parsed is not IDictionary<string, object> existing)
            {
                throw CreateCorruptConfigException();
            }

            root = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in existing)
            {
                if (string.Equals(pair.Key, LocalePropertyName, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(pair.Key, LocalePropertyName, StringComparison.Ordinal))
                {
                    continue;
                }

                root[pair.Key] = pair.Value;
            }
        }

        root[LocalePropertyName] = normalizedLocale;
        return serializer.Serialize(root);
#else
        JsonObject root;
        if (existingJson is null)
        {
            root = new JsonObject();
        }
        else
        {
            JsonNode? parsed;
            try
            {
                parsed = JsonNode.Parse(existingJson);
            }
            catch (Exception exception) when (exception is JsonException or ArgumentException)
            {
                throw CreateCorruptConfigException(exception);
            }

            if (parsed is not JsonObject existing)
            {
                throw CreateCorruptConfigException();
            }

            root = existing;
            var differentlyCasedKeys = root
                .Select(pair => pair.Key)
                .Where(key => string.Equals(key, LocalePropertyName, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(key, LocalePropertyName, StringComparison.Ordinal))
                .ToArray();
            foreach (var key in differentlyCasedKeys)
            {
                root.Remove(key);
            }
        }

        root[LocalePropertyName] = normalizedLocale;
        return root.ToJsonString(WriteJsonOptions);
#endif
    }

    private static InvalidDataException CreateCorruptConfigException(Exception? innerException = null) =>
        new("The Fiddler Classic CLI configuration file is invalid.", innerException);
}
