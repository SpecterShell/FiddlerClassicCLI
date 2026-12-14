// Verifies CLI command parsing and stable exit-code mappings.
using FiddlerClassicCLI.Host.Cli;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;
using FiddlerClassicCLI.Localization;

namespace FiddlerClassicCLI.Tests;

public sealed class CommandParsingTests
{
    [Fact]
    public void RootInstallIsRejectedWhileBridgeInstallRemainsAvailable()
    {
        var root = CreateRoot();
        Assert.DoesNotContain(root.Subcommands, command => command.Name == "install");
        Assert.NotEmpty(root.Parse("install").Errors);
        Assert.Empty(root.Parse("bridge install --json").Errors);
    }

    [Theory]
    [InlineData("doctor")]
    [InlineData("status --json")]
    [InlineData("capture start")]
    [InlineData("capture stop")]
    [InlineData("sessions list --min-id 1 --max-id 10 --method GET --host example --url path --status 200 --content-type json --process test --limit 10 --oldest-first")]
    [InlineData("sessions list --header-name Authorization --header-value Bearer --min-duration-ms 10 --max-duration-ms 500 --protocol HTTP/1.1 --min-body-bytes 1 --max-body-bytes 4096 --errors-only --body-contains needle --body-direction response --body-search-bytes 4096")]
    [InlineData("sessions watch --after-id 10 --timeout 5 --count 2 --jsonl --host example")]
    [InlineData("sessions show 1")]
    [InlineData("sessions body 1 --direction response --output -")]
    [InlineData("sessions clear --yes")]
    [InlineData("sessions remove --ids 1 2 --yes")]
    [InlineData("sessions save C:\\temp\\capture.saz --ids 1 2 --overwrite --yes")]
    [InlineData("sessions load C:\\temp\\capture.saz")]
    [InlineData("sessions replay 1 --unconditional --wait --timeout 20")]
    [InlineData("sessions export 1 --format curl --output -")]
    [InlineData("sessions export --format har --output C:\\temp\\capture.har --host example")]
    [InlineData("sessions diff 1 2")]
    [InlineData("sessions websocket 1 list --offset 0 --limit 10")]
    [InlineData("sessions websocket 1 get 2 --offset 0 --output -")]
    [InlineData("request send https://example.test/ --method POST --header Content-Type:text/plain --body hello --wait --timeout 20")]
    [InlineData("autoresponder status")]
    [InlineData("autoresponder configure --enable --permit-fallthrough --accept-connects --use-latency")]
    [InlineData("autoresponder rules list")]
    [InlineData("autoresponder rules add EXACT:https://example.test/ *drop --comment test --disable-on-match --latency-ms 50")]
    [InlineData("autoresponder rules update abc123 --match example --action *reset --disable --clear-comment --keep-enabled --latency-ms 0")]
    [InlineData("autoresponder rules move abc123 0")]
    [InlineData("autoresponder rules remove abc123 --yes")]
    [InlineData("autoresponder rules clear --yes")]
    [InlineData("autoresponder rules save C:\\temp\\rules.farx --overwrite --yes")]
    [InlineData("autoresponder rules load C:\\temp\\rules.farx --replace --yes")]
    [InlineData("breakpoints status")]
    [InlineData("breakpoints arms")]
    [InlineData("breakpoints arm request --method GET --host example.test --header-name X-Test --header-value yes --hold 30")]
    [InlineData("breakpoints arm response --status 500 --content-type json --persistent")]
    [InlineData("breakpoints disarm abc123")]
    [InlineData("breakpoints list --stage request --session-id 1")]
    [InlineData("breakpoints wait --after-sequence 1 --timeout 10 --stage response")]
    [InlineData("breakpoints show abc123")]
    [InlineData("breakpoints update abc123 --method POST --url https://example.test/ --set-header X-Test:yes --remove-header X-Old --body hello")]
    [InlineData("breakpoints resume abc123")]
    [InlineData("breakpoints abort abc123 --yes")]
    [InlineData("bridge install")]
    [InlineData("bridge uninstall --yes")]
    [InlineData("daemon start")]
    [InlineData("daemon status --json")]
    [InlineData("daemon stop")]
    [InlineData("mcp stdio")]
    [InlineData("mcp http --port 8878")]
    [InlineData("mcp service status")]
    [InlineData("mcp service configure --bind all --port 8878")]
    [InlineData("mcp service enable --yes")]
    [InlineData("mcp service disable --yes")]
    [InlineData("mcp clients list")]
    [InlineData("mcp clients authorize --name agent")]
    [InlineData("mcp clients deauthorize abc123 --yes")]
    [InlineData("mcp connections list")]
    [InlineData("mcp connections disconnect abc123 --yes")]
    [InlineData("config token show")]
    [InlineData("config token rotate")]
    public void ParsesApprovedCommands(string commandLine)
    {
        var root = CreateRoot();
        var result = root.Parse(commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("sessions list --limit 0")]
    [InlineData("sessions list --limit 1001")]
    [InlineData("sessions body 1 --direction sideways --output -")]
    [InlineData("sessions body 1 --direction response")]
    [InlineData("sessions watch --timeout 0")]
    [InlineData("sessions list --errors-only --successful-only")]
    [InlineData("autoresponder configure")]
    [InlineData("autoresponder configure --enable --disable")]
    [InlineData("autoresponder rules update abc123")]
    [InlineData("autoresponder rules update abc123 --comment value --clear-comment")]
    [InlineData("breakpoints arm request --hold 0")]
    [InlineData("breakpoints update abc123 --body value --body-file body.bin")]
    [InlineData("mcp http --port 0")]
    [InlineData("mcp service configure")]
    [InlineData("mcp service configure --bind invalid")]
    [InlineData("mcp service configure --port 65536")]
    public void RejectsInvalidCommandInput(string commandLine)
    {
        var result = CreateRoot().Parse(commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Assert.NotEmpty(result.Errors);
    }

    /// <summary>Checks every value-taking option can report a missing value without a validator throwing.</summary>
    [Fact]
    public void MissingOptionValuesReturnParserErrorsAcrossTheCommandTree()
    {
        var root = CreateRoot();
        CheckCommand(root, []);

        void CheckCommand(System.CommandLine.Command command, string[] path)
        {
            foreach (var option in command.Options.Where(option => option.Arity.MinimumNumberOfValues > 0))
            {
                string[] arguments = [.. path, option.Name];
                var result = root.Parse(arguments);
                Assert.True(result.Errors.Count > 0, $"Expected a missing-value error for {string.Join(' ', arguments)}.");
            }
            foreach (var child in command.Subcommands)
            {
                CheckCommand(child, [.. path, child.Name]);
            }
        }
    }

    [Theory]
    [InlineData(FiddlerClassicCLI.Protocol.ErrorCodes.Unavailable, ExitCodes.Unavailable)]
    [InlineData(FiddlerClassicCLI.Protocol.ErrorCodes.Timeout, ExitCodes.Timeout)]
    [InlineData(FiddlerClassicCLI.Protocol.ErrorCodes.NotFound, ExitCodes.Rejected)]
    [InlineData(FiddlerClassicCLI.Protocol.ErrorCodes.InvalidRequest, ExitCodes.Usage)]
    public void MapsStableBridgeErrorsToExitCodes(string error, int expected)
    {
        Assert.Equal(expected, ExitCodes.ForBridgeError(error));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SharedFiltersMapEveryFieldAndKeepWatchIdBoundsSeparate(bool includeIdBounds)
    {
        var command = new System.CommandLine.RootCommand();
        var filters = new SessionFilterOptions(includeIdBounds);
        filters.AddTo(command);
        var arguments = "--method POST --host example.test --url /path --status 201 --content-type json --process test-process "
            + "--header-name X-Test --header-value value --min-duration-ms 10 --max-duration-ms 500 --protocol HTTP/1.1 "
            + "--min-body-bytes 1 --max-body-bytes 4096 --errors-only --body-contains needle --body-direction request --body-search-bytes 2048";
        if (includeIdBounds)
        {
            arguments += " --min-id 1 --max-id 10";
        }

        var parsed = command.Parse(arguments.Split(' '));
        Assert.Empty(parsed.Errors);
        var request = filters.CreateRequest(parsed);
        Assert.Equal(includeIdBounds ? 1 : (int?)null, request.MinId);
        Assert.Equal(includeIdBounds ? 10 : (int?)null, request.MaxId);
        Assert.Equal("POST", request.Method);
        Assert.Equal("example.test", request.Host);
        Assert.Equal("/path", request.UrlContains);
        Assert.Equal(201, request.StatusCode);
        Assert.Equal("json", request.ContentType);
        Assert.Equal("test-process", request.Process);
        Assert.Equal("X-Test", request.HeaderName);
        Assert.Equal("value", request.HeaderValue);
        Assert.Equal(10, request.MinDurationMilliseconds);
        Assert.Equal(500, request.MaxDurationMilliseconds);
        Assert.Equal("HTTP/1.1", request.Protocol);
        Assert.Equal(1, request.MinBodyBytes);
        Assert.Equal(4096, request.MaxBodyBytes);
        Assert.True(request.IsError);
        Assert.Equal("needle", request.BodyContains);
        Assert.Equal(BodyDirections.Request, request.BodyDirection);
        Assert.Equal(2048, request.BodySearchBytes);
        Assert.Equal(includeIdBounds, command.Options.Any(option => option.Name == "--min-id"));
        Assert.Equal(includeIdBounds, command.Options.Any(option => option.Name == "--max-id"));
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("--errors-only", true)]
    [InlineData("--successful-only", false)]
    public void SharedFiltersPreserveDefaultsAndTriStateErrorSelection(string arguments, bool? expectedError)
    {
        var command = new System.CommandLine.RootCommand();
        var filters = new SessionFilterOptions();
        filters.AddTo(command);
        var parsed = command.Parse(arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Assert.Empty(parsed.Errors);
        var request = filters.CreateRequest(parsed);
        Assert.Null(request.MinId);
        Assert.Null(request.MaxId);
        Assert.Null(request.BodyContains);
        Assert.Equal(expectedError, request.IsError);
        Assert.Equal(BodyDirections.Response, request.BodyDirection);
        Assert.Equal(ProtocolConstants.DefaultBodySearchBytes, request.BodySearchBytes);
    }

    /// <summary>
    /// Builds a complete command tree with isolated test dependencies and short daemon timeouts.
    /// </summary>
    private static System.CommandLine.RootCommand CreateRoot()
    {
        ResourceText.Locale = "en-US";
        var bridge = new TestBridgeClient();
        var environment = new FiddlerEnvironment();
        var config = new ConfigStore(Path.Combine(Path.GetTempPath(), "FiddlerClassicCLITests", Guid.NewGuid().ToString("N")));
        var actions = new CliActions(
            bridge,
            new BridgeInstaller(environment),
            config,
            environment,
            new StatusService(bridge, environment));
        var daemonClient = new DaemonClient(
            "fiddler-classic-cli.exe",
            DaemonPipeNames.ForCurrentUser(),
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(1));
        return CommandFactory.Create(actions, daemonClient);
    }
}
