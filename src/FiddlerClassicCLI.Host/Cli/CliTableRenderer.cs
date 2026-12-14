// Sanitizes untrusted text for human terminal output and renders Unicode-width-aware CLI tables via Spectre.Console.
using System.Text;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace FiddlerClassicCLI.Host.Cli;

internal sealed record CliTableColumn(string Header, bool RightAlign = false, bool NoWrap = false);

internal static class CliTerminalText
{
    /// <summary>
    /// Visibly escapes terminal control characters, line breaks, and bidirectional overrides for human-readable CLI output
    /// while preserving normal Unicode, CJK characters, combining marks, and emoji sequences.
    /// Never apply this to JSON, JSONL, raw exports, or body byte streams.
    /// </summary>
    /// <param name="value">The untrusted text to display in a human-readable terminal view.</param>
    public static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        StringBuilder? builder = null;
        for (var index = 0; index < value.Length; index++)
        {
            var ch = value[index];
            if (!NeedsEscape(ch))
            {
                builder?.Append(ch);
                continue;
            }

            if (builder is null)
            {
                builder = new StringBuilder(value.Length + 8);
                builder.Append(value, 0, index);
            }

            switch (ch)
            {
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                default:
                    if (ch <= 0xFF)
                    {
                        builder.Append("\\x");
                        builder.Append(((int)ch).ToString("x2"));
                    }
                    else
                    {
                        builder.Append("\\u");
                        builder.Append(((int)ch).ToString("x4"));
                    }

                    break;
            }
        }

        return builder is null ? value : builder.ToString();
    }

    private static bool NeedsEscape(char ch)
    {
        // Escape C0 controls (including ESC, CR, LF, TAB, NUL), DEL, C1 controls, line/paragraph separators,
        // and Unicode directional override/isolate controls that can spoof displayed identifiers.
        return ch <= 0x1F
            || (ch >= 0x7F && ch <= 0x9F)
            || ch == '\u061C'
            || ch == '\u200E'
            || ch == '\u200F'
            || (ch >= '\u2028' && ch <= '\u202E')
            || (ch >= '\u2066' && ch <= '\u2069');
    }
}

internal static class CliTableRenderer
{
    private const int DefaultInteractiveWidth = 120;
    private const int RedirectedOutputWidth = 4096;
    private const int MinFlexibleColumnWidth = 12;

    /// <summary>
    /// Renders a sanitized, Unicode-width-aware table directly to the current output writer without caching console state.
    /// Emits adaptive borders in interactive terminals, falls back to vertically stacked records when an interactive terminal
    /// is too narrow for mandatory <c>NoWrap</c> columns, and emits plain ANSI-free ASCII borders when redirected or under <c>NO_COLOR</c>.
    /// </summary>
    /// <param name="columns">The localized column definitions.</param>
    /// <param name="rows">The raw cell strings (automatically sanitized and rendered without markup interpretation).</param>
    /// <param name="output">Optional target writer; defaults to the current <see cref="Console.Out"/>.</param>
    /// <param name="widthOverride">Optional explicit console width for deterministic tests.</param>
    /// <param name="interactiveOverride">Optional interactive-mode override for deterministic tests.</param>
    public static void WriteTable(
        IReadOnlyList<CliTableColumn> columns,
        IEnumerable<IReadOnlyList<string>> rows,
        TextWriter? output = null,
        int? widthOverride = null,
        bool? interactiveOverride = null)
    {
        var writer = output ?? Console.Out;
        var isInteractive = interactiveOverride ?? (output is null && !Console.IsOutputRedirected);
        var noColor = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
        var allowAnsi = isInteractive && !noColor;

        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = allowAnsi ? AnsiSupport.Detect : AnsiSupport.No,
            ColorSystem = allowAnsi ? ColorSystemSupport.Detect : ColorSystemSupport.NoColors,
            Interactive = isInteractive ? InteractionSupport.Detect : InteractionSupport.No,
            Out = new AnsiConsoleOutput(writer)
        });

        var targetWidth = widthOverride.HasValue
            ? Math.Max(20, widthOverride.Value)
            : (isInteractive ? GetSafeInteractiveWidth() : RedirectedOutputWidth);
        console.Profile.Width = targetWidth;

        var sanitizedHeaders = new string[columns.Count];
        var headerCells = new Text[columns.Count];
        for (var i = 0; i < columns.Count; i++)
        {
            sanitizedHeaders[i] = CliTerminalText.Sanitize(columns[i].Header);
            headerCells[i] = new Text(sanitizedHeaders[i], Style.Plain);
        }

        var sanitizedRows = new List<string[]>();
        foreach (var row in rows)
        {
            var values = new string[columns.Count];
            for (var i = 0; i < columns.Count; i++)
            {
                values[i] = CliTerminalText.Sanitize(i < row.Count ? row[i] : string.Empty);
            }

            sanitizedRows.Add(values);
        }

        if (isInteractive && NeedsVerticalFallback(console, columns, headerCells, sanitizedRows, targetWidth))
        {
            WriteVerticalRecords(writer, sanitizedHeaders, sanitizedRows);
            return;
        }

        var table = new Table
        {
            // Align with CLI documentation: plain ASCII borders whenever redirected or NO_COLOR disables ANSI styling.
            Border = allowAnsi ? TableBorder.Simple : TableBorder.Ascii,
            ShowHeaders = true
        };

        for (var i = 0; i < columns.Count; i++)
        {
            var tableColumn = new TableColumn(headerCells[i])
            {
                Alignment = columns[i].RightAlign ? Justify.Right : Justify.Left,
                NoWrap = columns[i].NoWrap
            };
            table.AddColumn(tableColumn);
        }

        foreach (var row in sanitizedRows)
        {
            var cells = new IRenderable[columns.Count];
            for (var i = 0; i < columns.Count; i++)
            {
                cells[i] = new Text(row[i], Style.Plain);
            }

            table.AddRow(cells);
        }

        console.Write(table);
    }

    private static bool NeedsVerticalFallback(
        IAnsiConsole console,
        IReadOnlyList<CliTableColumn> columns,
        Text[] headerCells,
        List<string[]> sanitizedRows,
        int targetWidth)
    {
        var options = RenderOptions.Create(console);
        // TableBorder.Simple / Ascii uses 1-cell padding on each side of each column plus outer/inner separators.
        var requiredWidth = columns.Count + 1;
        for (var col = 0; col < columns.Count; col++)
        {
            var headerWidth = ((IRenderable)headerCells[col]).Measure(options, int.MaxValue).Max;
            var maxCellWidth = headerWidth;
            foreach (var row in sanitizedRows)
            {
                var cellWidth = ((IRenderable)new Text(row[col], Style.Plain)).Measure(options, int.MaxValue).Max;
                if (cellWidth > maxCellWidth)
                {
                    maxCellWidth = cellWidth;
                }
            }

            var minColWidth = columns[col].NoWrap
                ? maxCellWidth
                : Math.Min(maxCellWidth, Math.Max(headerWidth, MinFlexibleColumnWidth));
            requiredWidth += minColWidth + 2;
        }

        return targetWidth < requiredWidth;
    }

    private static void WriteVerticalRecords(TextWriter writer, string[] headers, List<string[]> rows)
    {
        if (rows.Count == 0)
        {
            writer.WriteLine(string.Join(" | ", headers));
            return;
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            if (rowIndex > 0)
            {
                writer.WriteLine();
            }

            var row = rows[rowIndex];
            for (var col = 0; col < headers.Length; col++)
            {
                writer.WriteLine($"{headers[col]}: {row[col]}");
            }
        }
    }

    private static int GetSafeInteractiveWidth()
    {
        try
        {
            var width = Console.WindowWidth;
            return width > 0 ? width : DefaultInteractiveWidth;
        }
        catch (IOException)
        {
            return DefaultInteractiveWidth;
        }
    }
}
