// Carries resource identity with canonical English failures across exception and IPC boundaries.
using System.Globalization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Localization;

internal static class ResourceErrors
{
    private const string KeySlot = "FiddlerClassicCLI.ResourceKey";
    private const string ArgumentsSlot = "FiddlerClassicCLI.MessageArguments";

    /// <summary>Attaches message identity while leaving the exception's canonical English message intact.</summary>
    /// <typeparam name="T">The existing exception type, preserving error and exit-code mapping.</typeparam>
    /// <param name="exception">The failure to annotate.</param>
    /// <param name="key">A stable key in the English catalog.</param>
    /// <param name="args">Invariant values already used by the canonical message.</param>
    internal static T Attach<T>(T exception, string key, params object?[] args) where T : Exception
    {
        exception.Data[KeySlot] = key;
        exception.Data[ArgumentsSlot] = Arguments(args);
        return exception;
    }

    internal static void Copy(Exception source, Exception destination)
    {
        if (Find(source) is not Exception annotated) return;
        destination.Data[KeySlot] = annotated.Data[KeySlot];
        destination.Data[ArgumentsSlot] = annotated.Data[ArgumentsSlot];
    }

    internal static void Copy(BridgeError source, Exception destination)
    {
        if (source.ResourceKey is null) return;
        destination.Data[KeySlot] = source.ResourceKey;
        destination.Data[ArgumentsSlot] = source.MessageArguments ?? Array.Empty<string>();
    }

    /// <summary>Restores optional wire message identity without changing the exception type or English message.</summary>
    /// <typeparam name="T">The caller's stable error type.</typeparam>
    /// <param name="source">An optional error envelope received from the peer.</param>
    /// <param name="exception">The canonical English failure constructed by the caller.</param>
    /// <returns>The annotated failure, ready to throw.</returns>
    internal static T From<T>(BridgeError? source, T exception) where T : Exception
    {
        if (source is not null) Copy(source, exception);
        return exception;
    }

    internal static string? GetKey(Exception error) => Find(error)?.Data[KeySlot] as string;

    internal static string Localize(Exception error, string locale)
    {
        var annotated = Find(error);
        return Format(annotated?.Data[KeySlot] as string,
            annotated?.Data[ArgumentsSlot] as string[], error.Message, locale);
    }

    internal static string Localize(BridgeError error, string locale) =>
        Format(error.ResourceKey, error.MessageArguments, error.Message, locale);

    internal static void Apply(BridgeError target, Exception error)
    {
        var annotated = Find(error);
        target.ResourceKey = annotated?.Data[KeySlot] as string;
        target.MessageArguments = annotated?.Data[ArgumentsSlot] as string[];
    }

    internal static void Apply(BridgeError target, string key, params object?[] args)
    {
        target.ResourceKey = key;
        target.MessageArguments = Arguments(args);
    }

    private static Exception? Find(Exception? error)
    {
        // Bound traversal even if a custom exception supplies an unusual inner-error chain.
        for (var depth = 0; error is not null && depth < 16; depth++, error = error.InnerException)
            if (error.Data[KeySlot] is string) return error;
        return null;
    }

    private static string[] Arguments(object?[] args) => args.Select(value =>
        Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty).ToArray();

    private static string Format(string? key, string[]? args, string fallback, string locale)
    {
        if (key is null || key.Length > 256 || args?.Length > 32 || !ResourceText.HasKey(key)) return fallback;
        try
        {
            // Wire arguments must satisfy the template even when the peer supplies an empty array.
            // Ordinary catalog reads intentionally allow unformatted templates and literal braces.
            var catalog = new LocaleCatalog(locale);
            return string.Format(LocaleCatalog.GetFormattingCulture(catalog.Locale), catalog.Get(key),
                (args ?? Array.Empty<string>()).Cast<object?>().ToArray());
        }
        catch (FormatException) { return fallback; }
    }
}
