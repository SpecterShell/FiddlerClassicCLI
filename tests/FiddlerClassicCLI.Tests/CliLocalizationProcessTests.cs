// Verifies the standalone host selects localized help while keeping JSON failures canonical without executing actions.
using System.Text.Json;
using FiddlerClassicCLI.Host.Cli;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed partial class CliProcessTests
{
    [Theory]
    [InlineData("en", "Manage the application language")]
    [InlineData("zh-Hans", "管理应用程序语言")]
    public async Task StandaloneLocaleHelpUsesTheInvocationOverride(string locale, string expected)
    {
        var result = await RunCli("config locale --help", locale);
        Assert.Equal(0, result.ExitCode);
        Assert.Contains(expected, result.StandardOutput, StringComparison.Ordinal);
        Assert.Contains("--locale", result.StandardOutput, StringComparison.Ordinal);
        Assert.True(string.IsNullOrWhiteSpace(result.StandardError));
    }

    [Fact]
    public async Task StandaloneChineseJsonParserFailureRemainsEnglishAndKeepsStdoutEmpty()
    {
        var result = await RunCli("sessions body 1 --output - --json", "zh-Hans");
        Assert.Equal(ExitCodes.Usage, result.ExitCode);
        Assert.True(string.IsNullOrWhiteSpace(result.StandardOutput));
        using var document = JsonDocument.Parse(result.StandardError);
        var error = document.RootElement.GetProperty("error");
        Assert.Equal(ErrorCodes.InvalidRequest, error.GetProperty("code").GetString());
        Assert.DoesNotContain(error.GetProperty("message").GetString()!,
            character => character >= '\u4e00' && character <= '\u9fff');
    }

    [Fact]
    public async Task StandaloneColonLocaleLocalizesBuiltInDescriptionsAndLibraryHeadings()
    {
        var result = await RunCli("--locale:zh-Hans --help");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("用法:", result.StandardOutput, StringComparison.Ordinal);
        Assert.Contains("显示帮助和用法信息。", result.StandardOutput, StringComparison.Ordinal);
        Assert.Contains("显示版本信息。", result.StandardOutput, StringComparison.Ordinal);
        Assert.DoesNotContain("Show help", result.StandardOutput, StringComparison.Ordinal);
        Assert.DoesNotContain("Show version", result.StandardOutput, StringComparison.Ordinal);
        Assert.True(string.IsNullOrWhiteSpace(result.StandardError));
    }

    [Theory]
    [InlineData("--json=true", true)]
    [InlineData("--json:false", false)]
    [InlineData("--json=invalid", true)]
    public async Task StandaloneJsonOptionValuesSelectTheParserErrorFormat(string option, bool json)
    {
        var result = await RunCli("sessions show " + option, "zh-Hans");
        Assert.Equal(ExitCodes.Usage, result.ExitCode);
        Assert.True(string.IsNullOrWhiteSpace(result.StandardOutput));
        if (json)
        {
            using var document = JsonDocument.Parse(result.StandardError);
            var error = document.RootElement.GetProperty("error");
            Assert.Equal(ErrorCodes.InvalidRequest, error.GetProperty("code").GetString());
            Assert.DoesNotContain(error.GetProperty("message").GetString()!,
                character => character >= '\u4e00' && character <= '\u9fff');
        }
        else
        {
            Assert.Contains("用法:", result.StandardError, StringComparison.Ordinal);
            Assert.Contains("显示帮助和用法信息。", result.StandardError, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("daemon configure --shutdown --json", true)]
    [InlineData("daemon configure --idle-minutes --json=true", true)]
    [InlineData("daemon configure --shutdown --json:false", false)]
    [InlineData("daemon configure --idle-minutes --json false", false)]
    [InlineData("config locale show --locale --json", true)]
    public async Task MissingValuesPreserveJsonDiagnosticIntent(string arguments, bool json)
    {
        var result = await RunCli(arguments, "zh-Hans");
        Assert.Equal(ExitCodes.Usage, result.ExitCode);
        Assert.True(string.IsNullOrWhiteSpace(result.StandardOutput));
        if (json)
        {
            using var document = JsonDocument.Parse(result.StandardError);
            var error = document.RootElement.GetProperty("error");
            Assert.Equal(ErrorCodes.InvalidRequest, error.GetProperty("code").GetString());
            Assert.DoesNotContain(error.GetProperty("message").GetString()!,
                character => character >= '\u4e00' && character <= '\u9fff');
        }
        else Assert.Contains("用法:", result.StandardError, StringComparison.Ordinal);
    }
}
