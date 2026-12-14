// Verifies terminal text sanitization and Spectre.Console table rendering across Unicode, markup-like text, narrow widths, NO_COLOR, and redirected stdout.
using FiddlerClassicCLI.Host.Cli;

namespace FiddlerClassicCLI.Tests;

public sealed class CliTableRendererTests
{
    [Fact]
    public void TerminalTextSanitizerEscapesControlsAndBidiWhilePreservingCjkCombiningAndEmoji()
    {
        const string safe = "https://example.test/中文/日本語/한국어/e\u0301/😀/👨\u200D👩\u200D👧\u200D👦";
        Assert.Same(safe, CliTerminalText.Sanitize(safe));

        var unsafeText = "ok\x1b[31mred\r\n\t\x00\x7f\x9b" + "2J\u202eabc\u2066def";
        var sanitized = CliTerminalText.Sanitize(unsafeText);
        Assert.DoesNotContain("\x1b", sanitized, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", sanitized, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", sanitized, StringComparison.Ordinal);
        Assert.DoesNotContain("\u202e", sanitized, StringComparison.Ordinal);
        Assert.DoesNotContain("\u2066", sanitized, StringComparison.Ordinal);
        Assert.Equal(@"ok\x1b[31mred\r\n\t\x00\x7f\x9b2J\u202eabc\u2066def", sanitized);
    }

    [Fact]
    public void TableRendererHandlesMarkupLikeCellsCjkEmojiRedirectedModeAndConsoleOutSwaps()
    {
        var columns = new[]
        {
            new CliTableColumn("ID", RightAlign: true, NoWrap: true),
            new CliTableColumn("名称"),
            new CliTableColumn("URL")
        };
        var longId = "0123456789abcdef0123456789abcdef";
        var rows = new IReadOnlyList<string>[]
        {
            [longId, "[red]测试[/] 😀", "https://example.test/path/\x1b[31minject\x1b[0m?q=日本語"]
        };

        using var redirected = new StringWriter();
        CliTableRenderer.WriteTable(columns, rows, output: redirected, interactiveOverride: false);
        var plain = redirected.ToString();

        Assert.DoesNotContain("\x1b", plain, StringComparison.Ordinal);
        Assert.Contains(longId, plain, StringComparison.Ordinal);
        Assert.Contains("[red]测试[/] 😀", plain, StringComparison.Ordinal);
        Assert.Contains(@"\x1b[31minject\x1b[0m", plain, StringComparison.Ordinal);
        Assert.Contains("日本語", plain, StringComparison.Ordinal);

        // Verify Console.SetOut redirection is picked up freshly on every call (never cached statically).
        var originalOut = Console.Out;
        try
        {
            using var first = new StringWriter();
            Console.SetOut(first);
            CliTableRenderer.WriteTable([new CliTableColumn("ID")], [["first-capture"]], interactiveOverride: false);
            Assert.Contains("first-capture", first.ToString(), StringComparison.Ordinal);

            using var second = new StringWriter();
            Console.SetOut(second);
            CliTableRenderer.WriteTable([new CliTableColumn("ID")], [["second-capture"]], interactiveOverride: false);
            Assert.Contains("second-capture", second.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("second-capture", first.ToString(), StringComparison.Ordinal);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Theory]
    [InlineData(40)]
    [InlineData(60)]
    [InlineData(80)]
    [InlineData(120)]
    public void ProductionTableSchemasNeverCollapseToEllipsisOrLoseActionableIds(int width)
    {
        var clientId = "0123456789abcdef0123456789abcdef";
        var connectionId = "conn-fedcba9876543210fedcba9876543210";
        var timestamp = "2026-12-14T06:00:00.0000000Z";

        var cases = new (CliTableColumn[] Columns, IReadOnlyList<string>[] Rows, string[] MustContain)[]
        {
            (
                [
                    new("ID", RightAlign: true, NoWrap: true),
                    new("METHOD", NoWrap: true),
                    new("STATUS", RightAlign: true, NoWrap: true),
                    new("PROCESS", NoWrap: true),
                    new("URL")
                ],
                [["42", "POST", "200", "chrome:1234", "https://example.test/api/中文?x=1"]],
                ["42", "POST", "200", "chrome:1234", "中文"]
            ),
            (
                [
                    new("ID", RightAlign: true, NoWrap: true),
                    new("DIRECTION", NoWrap: true),
                    new("OPCODE", NoWrap: true),
                    new("BYTES", RightAlign: true, NoWrap: true),
                    new("FINAL", NoWrap: true),
                    new("TIMESTAMP", NoWrap: true)
                ],
                [["7", "received", "Text", "1024", "True", timestamp]],
                ["7", "received", "Text", "1024", timestamp]
            ),
            (
                [
                    new("ID", NoWrap: true),
                    new("ACTIVE", RightAlign: true, NoWrap: true),
                    new("LAST SEEN", NoWrap: true),
                    new("NAME")
                ],
                [[clientId, "2", timestamp, "Codex Agent 中文"]],
                [clientId, timestamp, "Codex"]
            ),
            (
                [
                    new("STATE", NoWrap: true),
                    new("ACTIVE", RightAlign: true, NoWrap: true),
                    new("REQUESTS", RightAlign: true, NoWrap: true),
                    new("REMOTE", NoWrap: true),
                    new("ID", NoWrap: true),
                    new("CLIENTS")
                ],
                [["authorized", "1", "15", "127.0.0.1:54321", connectionId, "ClientA, ClientB"]],
                ["authorized", "127.0.0.1:54321", connectionId, "ClientA"]
            )
        };

        foreach (var testCase in cases)
        {
            using var writer = new StringWriter();
            CliTableRenderer.WriteTable(testCase.Columns, testCase.Rows, output: writer, widthOverride: width, interactiveOverride: true);
            var rendered = writer.ToString();
            Assert.NotEqual("…", rendered.Trim());
            foreach (var token in testCase.MustContain)
            {
                Assert.Contains(token, rendered, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void NoColorInteractiveTableUsesPlainAsciiBordersWithoutAnsiEscapes()
    {
        var previous = Environment.GetEnvironmentVariable("NO_COLOR");
        try
        {
            Environment.SetEnvironmentVariable("NO_COLOR", "1");
            using var writer = new StringWriter();
            CliTableRenderer.WriteTable(
                [new CliTableColumn("ID", NoWrap: true), new CliTableColumn("NAME")],
                [["1", "alpha"]],
                output: writer,
                widthOverride: 120,
                interactiveOverride: true);
            var rendered = writer.ToString();
            Assert.DoesNotContain("\x1b", rendered, StringComparison.Ordinal);
            Assert.DoesNotContain("─", rendered, StringComparison.Ordinal);
            Assert.Contains("+", rendered, StringComparison.Ordinal);
            Assert.Contains("alpha", rendered, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable("NO_COLOR", previous);
        }
    }

    [Fact]
    public void WriteQueuedResultSanitizesCapturedUrlForHumanOutputWhilePreservingJson()
    {
        var rawUrl = "https://example.test/\x1b[31mred\x1b[0m/\u202espoof";
        var queued = new CliQueuedResult
        {
            Queued = new FiddlerClassicCLI.Protocol.QueuedResponse { Accepted = true, Message = "Queued" },
            CapturedSession = new FiddlerClassicCLI.Protocol.SessionSummary { Id = 9, StatusCode = 200, Url = rawUrl }
        };

        var originalOut = Console.Out;
        try
        {
            using var human = new StringWriter();
            Console.SetOut(human);
            CliOutput.Write(queued, json: false, () => CommandHelpers.WriteQueuedResult(queued));
            var humanText = human.ToString();
            Assert.DoesNotContain("\x1b", humanText, StringComparison.Ordinal);
            Assert.DoesNotContain("\u202e", humanText, StringComparison.Ordinal);
            Assert.Contains(@"\x1b[31mred\x1b[0m/\u202espoof", humanText, StringComparison.Ordinal);

            using var jsonWriter = new StringWriter();
            Console.SetOut(jsonWriter);
            CliOutput.Write(queued, json: true, () => CommandHelpers.WriteQueuedResult(queued));
            using var doc = System.Text.Json.JsonDocument.Parse(jsonWriter.ToString());
            Assert.Equal(rawUrl, doc.RootElement.GetProperty("capturedSession").GetProperty("url").GetString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }
}
