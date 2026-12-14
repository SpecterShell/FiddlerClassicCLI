// Stores one application-language preference independently of credentials and daemon configuration.
using System.Text;

namespace FiddlerClassicCLI.Localization;

internal sealed class LocalePreferenceStore
{
    private static readonly object WriteLock = new object();
    internal LocalePreferenceStore(string? directory = null)
    {
        Path = System.IO.Path.Combine(directory ?? System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FiddlerClassicCLI"), "locale.txt");
    }

    internal string Path { get; }

    internal string Read()
    {
        try
        {
            // Atomic replacement stays available while in-place writes cannot invalidate the size bound.
            using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (stream.Length > 64) return "system";
            using var reader = new StreamReader(stream, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
            return LocaleSelection.NormalizePreference(reader.ReadToEnd().TrimStart('\uFEFF').Trim());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return "system";
        }
    }

    internal void Save(string preference)
    {
        var normalized = LocaleSelection.NormalizePreference(preference);
        lock (WriteLock)
        {
            const int maxAttempts = 4;
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    UserFileSecurity.WriteAllTextAtomically(Path, normalized + "\n");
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
}
