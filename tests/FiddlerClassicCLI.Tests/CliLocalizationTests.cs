// Checks multilingual CLI presentation and canonical machine contracts with isolated preferences and fake traffic.
using System.CommandLine;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using FiddlerClassicCLI.Host.Cli;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class CliLocalizationTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "FiddlerClassicCLITests", Guid.NewGuid().ToString("N"));
    private readonly string _originalLocale = ResourceText.Locale;
    private readonly CultureInfo _originalUiCulture = CultureInfo.CurrentUICulture;
    private readonly CultureInfo _originalCulture = CultureInfo.CurrentCulture;

    [Theory]
    [InlineData("zh-Hans", "--locale", "EN", "en")]
    [InlineData("en", "--locale=ZH-hans", "", "zh-Hans")]
    [InlineData("en", "--locale:ZH-hans", "", "zh-Hans")]
    public void InvocationLocaleWinsBeforeTreeCreationWithoutChangingDataCulture(
        string saved, string option, string value, string expected)
    {
        var store = new LocalePreferenceStore(_directory);
        store.Save(saved);
        string[] arguments = value.Length == 0 ? ["sessions", option] : ["sessions", option, value];
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        CliLocale.Initialize(arguments, store);
        Assert.Equal(expected, ResourceText.Locale);
        Assert.Equal(expected, CultureInfo.CurrentUICulture.Name);
        Assert.Equal("fr-FR", CultureInfo.CurrentCulture.Name);
        var (actions, daemon) = Services();
        var root = CommandFactory.Create(actions, daemon, localeStore: store);
        Assert.Empty(root.Parse(arguments).Errors);
        Assert.Equal(ResourceText.Current("Cli.CommandFactory.UnofficialCLIAndMCPServerForFiddler"), root.Description);
    }

    [Theory]
    [InlineData("zh-Hans", "captured", "捕获")]
    [InlineData("en", "捕获", "captured")]
    public void NestedGroupHelpUsesSelectedLocaleAndRecursiveOption(string locale, string absent, string expected)
    {
        var store = new LocalePreferenceStore(_directory);
        var arguments = new[] { "sessions", "websocket", "1", "--locale=" + locale, "--help" };
        CliLocale.Initialize(arguments, store);
        var (actions, daemon) = Services();
        var result = Capture(() => CliLocale.Invoke(arguments, actions, daemon, store));
        Assert.Equal(0, result.Code);
        Assert.Contains(expected, result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain(absent, result.Output, StringComparison.Ordinal);
        Assert.Contains("--locale", result.Output, StringComparison.Ordinal);
        Assert.Empty(result.Error);
        Assert.False(File.Exists(store.Path));
    }

    [Theory]
    [InlineData("sessions", "show", "--locale=zh-Hans", "--json")]
    [InlineData("sessions", "show", "--locale=zh-Hans", "--json=true")]
    [InlineData("sessions", "show", "--locale:zh-Hans", "--json:true")]
    [InlineData("sessions", "show", "--locale=zh-Hans", "--json=invalid")]
    [InlineData("sessions", "show", "--locale=zh-Hans", "--json:invalid")]
    [InlineData("daemon", "configure", "--shutdown", "--json", "--locale=zh-Hans")]
    [InlineData("daemon", "configure", "--idle-minutes", "--json", "--locale=zh-Hans")]
    [InlineData("config", "locale", "show", "--locale", "--json")]
    [InlineData("sessions", "body", "1", "--output", "-", "--locale=zh-Hans", "--json")]
    [InlineData("daemon", "configure", "--idle-minutes", "0", "--locale=zh-Hans", "--json")]
    [InlineData("mcp", "service", "configure", "--bind", "invalid", "--locale=zh-Hans", "--json")]
    [InlineData("config", "locale", "set", "invalid", "--locale=zh-Hans", "--json")]
    [InlineData("sessions", "--locale=invalid", "--json")]
    public void JsonParserErrorsAreEnglishAndNeverInvokeActions(params string[] arguments)
    {
        var store = new LocalePreferenceStore(_directory);
        store.Save("zh-Hans");
        CliLocale.Initialize(arguments, store);
        var (actions, daemon) = Services();
        var result = Capture(() => CliLocale.Invoke(arguments, actions, daemon, store));
        Assert.Equal(ExitCodes.Usage, result.Code);
        Assert.Empty(result.Output);
        using var document = JsonDocument.Parse(result.Error);
        var error = document.RootElement.GetProperty("error");
        Assert.Equal(ErrorCodes.InvalidRequest, error.GetProperty("code").GetString());
        Assert.DoesNotContain(error.GetProperty("message").GetString()!, character => character >= '\u4e00' && character <= '\u9fff');
        Assert.Equal("zh-Hans", store.Read());
        using var configDocument = JsonDocument.Parse(File.ReadAllText(store.Path));
        Assert.Equal("zh-Hans", configDocument.RootElement.GetProperty("Locale").GetString());
        Assert.False(configDocument.RootElement.TryGetProperty("HttpBearerToken", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("--json=false")]
    [InlineData("--json:false")]
    public void HumanParserErrorsKeepHelpOnStderrAndExitTwo(string? jsonOption)
    {
        var store = new LocalePreferenceStore(_directory);
        string[] arguments = ["daemon", "configure", "--idle-minutes", "0", "--locale=zh-Hans"];
        if (jsonOption is not null) arguments = [.. arguments, jsonOption];
        CliLocale.Initialize(arguments, store);
        var (actions, daemon) = Services();
        var result = Capture(() => CliLocale.Invoke(arguments, actions, daemon, store));
        Assert.Equal(ExitCodes.Usage, result.Code);
        Assert.Empty(result.Output);
        Assert.Contains("必须介于", result.Error, StringComparison.Ordinal);
        Assert.Contains("--idle-minutes", result.Error, StringComparison.Ordinal);
        Assert.Contains(ResourceText.Current("Cli.HelpOptionDescription"), result.Error, StringComparison.Ordinal);
        Assert.False(Directory.Exists(_directory));
    }

    [Fact]
    public void LocaleSettingsUpdateConfigJsonWithoutCreatingCredentialsAndPreserveExistingFields()
    {
        var store = new LocalePreferenceStore(_directory);
        var (actions, daemon) = Services();
        string[] set = ["config", "locale", "set", "ZH-hans", "--locale=en", "--json"];
        CliLocale.Initialize(set, store);
        var result = Capture(() => CliLocale.Invoke(set, actions, daemon, store));
        Assert.Equal(0, result.Code);
        using (var document = JsonDocument.Parse(result.Output))
        {
            Assert.Equal("zh-Hans", document.RootElement.GetProperty("preference").GetString());
            Assert.Equal("en", document.RootElement.GetProperty("effectiveLocale").GetString());
        }
        Assert.Equal("zh-Hans", store.Read());
        Assert.Equal(Path.Combine(_directory, "config.json"), store.Path);
        using (var config = JsonDocument.Parse(File.ReadAllText(store.Path)))
        {
            Assert.Equal("zh-Hans", config.RootElement.GetProperty("Locale").GetString());
            Assert.False(config.RootElement.TryGetProperty("HttpBearerToken", out _));
        }

        string[] show = ["config", "locale", "show"];
        CliLocale.Initialize(show, store);
        var shown = Capture(() => CliLocale.Invoke(show, actions, daemon, store));
        Assert.Equal(0, shown.Code);
        Assert.Contains("语言偏好：zh-Hans", shown.Output, StringComparison.Ordinal);
        Assert.Contains("实际语言：zh-Hans", shown.Output, StringComparison.Ordinal);

        // Hydrating ConfigStore preserves the saved Locale, and subsequent locale updates preserve credentials/port.
        var configStore = new ConfigStore(_directory);
        var hydrated = configStore.GetOrCreate();
        Assert.Equal("zh-Hans", hydrated.Locale);
        configStore.ConfigureHttpService(new ConfigureHttpServiceRequest { Port = 9188 });
        var token = configStore.GetOrCreate().HttpBearerToken;

        string[] switchToJa = ["config", "locale", "set", "ja", "--json"];
        CliLocale.Initialize(switchToJa, store);
        Assert.Equal(0, Capture(() => CliLocale.Invoke(switchToJa, actions, daemon, store)).Code);
        var afterSwitch = configStore.GetOrCreate();
        Assert.Equal("ja", afterSwitch.Locale);
        Assert.Equal(9188, afterSwitch.HttpPort);
        Assert.Equal(token, afterSwitch.HttpBearerToken);
    }

    [Fact]
    public void HumanErrorsLocalizeMetadataWhileJsonKeepsEnglish()
    {
        ResourceText.Locale = "zh-Hans";
        var error = ResourceErrors.Attach(new BridgeClientException(ErrorCodes.ConfirmationRequired,
            ResourceText.English("Cli.ConfirmationRequired")),
            "Cli.ConfirmationRequired");
        var human = Capture(() => CliOutput.Error(error, json: false));
        var json = Capture(() => CliOutput.Error(error, json: true));
        Assert.Contains("需要确认", human.Error, StringComparison.Ordinal);
        Assert.Contains("--yes", human.Error, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(json.Error);
        Assert.Equal(error.Message, document.RootElement.GetProperty("error").GetProperty("message").GetString());
        Assert.StartsWith("Confirmation", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DoctorDisplayMetadataDoesNotChangeCanonicalDiagnosticJson()
    {
        ResourceText.Locale = "zh-Hans";
        var check = new DoctorCheck("windows", true, ResourceText.English("Cli.CliActions.WindowsIsRequired"))
        {
            ResourceKey = "Cli.CliActions.WindowsIsRequired"
        };
        Assert.Equal("需要 Windows。", check.DisplayDetails);
        var result = Capture(() =>
        {
            CliOutput.Write(check, json: true);
            return 0;
        });
        using var document = JsonDocument.Parse(result.Output);
        Assert.Equal("Windows is required.", document.RootElement.GetProperty("details").GetString());
        Assert.False(document.RootElement.TryGetProperty("displayDetails", out _));
        Assert.False(document.RootElement.TryGetProperty("resourceKey", out _));
    }

    [Theory]
    [InlineData("zh-Hans")]
    [InlineData("en")]
    public void EveryCommandAndOptionDescriptionUsesTheSelectedCatalog(string locale)
    {
        ResourceText.Locale = locale;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
        var (actions, daemon) = Services();
        Visit(CommandFactory.Create(actions, daemon, localeStore: new LocalePreferenceStore(_directory)));

        void Visit(Command command)
        {
            if (!string.IsNullOrWhiteSpace(command.Description)) Check(command.Description);
            foreach (var option in command.Options)
                if (!string.IsNullOrWhiteSpace(option.Description)) Check(option.Description);
            foreach (var argument in command.Arguments)
                if (!string.IsNullOrWhiteSpace(argument.Description)) Check(argument.Description);
            foreach (var child in command.Subcommands) Visit(child);
        }

        void Check(string description)
        {
            var chinese = description.Any(character => character >= '\u4e00' && character <= '\u9fff');
            Assert.Equal(locale == "zh-Hans", chinese);
        }
    }

    [Fact]
    public void SessionHumanOutputTranslatesHeadingsAndPreservesTraffic()
    {
        ResourceText.Locale = "zh-Hans";
        var bridge = new TestBridgeClient
        {
            Handler = (_, _) => new SessionDetails
            {
                Summary = new SessionSummary { Id = 17, Method = "GET", Url = "http://example.test/original", StatusCode = 200 },
                RequestHeaders = [new HeaderDto { Name = "X-Original", Value = "Keep: exact" }],
                ResponseHeaders = [new HeaderDto { Name = "X-Response", Value = "unchanged" }]
            }
        };
        var (actions, daemon) = Services(bridge);
        var root = CommandFactory.Create(actions, daemon, localeStore: new LocalePreferenceStore(_directory));
        var result = Capture(() => root.Parse(["sessions", "show", "17"]).Invoke());
        Assert.Equal(0, result.Code);
        Assert.Contains("请求标头", result.Output, StringComparison.Ordinal);
        Assert.Contains("响应标头", result.Output, StringComparison.Ordinal);
        Assert.Contains("GET http://example.test/original", result.Output, StringComparison.Ordinal);
        Assert.Contains("X-Original: Keep: exact", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void McpDescriptionsRemainEnglishThroughStandardReflection()
    {
        ResourceText.Locale = "zh-Hans";
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
        Type[] types = [typeof(FiddlerTools), typeof(AutoResponderTools), typeof(BreakpointTools), typeof(SessionSummaryTools)];
        Assert.Equal(ResourceText.English("Mcp.FiddlerTools.GetFiddlerClassicInstallationProcessBridgeProxy"),
            new LocaleCatalog("zh-Hans").Get("Mcp.FiddlerTools.GetFiddlerClassicInstallationProcessBridgeProxy"));
        foreach (var type in types)
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (method.GetCustomAttribute<DescriptionAttribute>() is not { } description) continue;
                Assert.IsType<ResourceDescriptionAttribute>(description);
                Assert.DoesNotContain(description.Description, character => character >= '\u4e00' && character <= '\u9fff');
                foreach (var parameter in method.GetParameters())
                {
                    if (parameter.GetCustomAttribute<DescriptionAttribute>() is not { } parameterDescription) continue;
                    Assert.IsType<ResourceDescriptionAttribute>(parameterDescription);
                    Assert.DoesNotContain(parameterDescription.Description, character => character >= '\u4e00' && character <= '\u9fff');
                }
            }
        Assert.Equal(CaptureGuidance.Start, ResourceText.Current(CaptureGuidance.StartKey));
        Assert.Equal(ResourceText.English(CaptureGuidance.StartKey),
            typeof(FiddlerTools).GetMethod(nameof(FiddlerTools.StartCapture))!.GetCustomAttribute<DescriptionAttribute>()!.Description);
    }

    [Fact]
    public void AtPrefixedTokensAreNeverExpandedAsResponseFiles()
    {
        Directory.CreateDirectory(_directory);
        var secretFile = Path.Combine(_directory, "existing-file.txt");
        File.WriteAllText(secretFile, "--unknown-expanded-option");
        string? capturedBodyBase64 = null;
        string? capturedUrlFilter = null;
        var bridge = new TestBridgeClient
        {
            Handler = (operation, payload) =>
            {
                if (operation == Operations.SendRequest)
                {
                    capturedBodyBase64 = ((SendRequestRequest)payload).BodyBase64;
                    return new QueuedResponse { Accepted = true, ExpectedMethod = "POST", ExpectedUrl = "http://127.0.0.1/test" };
                }

                if (operation == Operations.ListSessions)
                {
                    capturedUrlFilter = ((ListSessionsRequest)payload).UrlContains;
                    return new ListSessionsResponse { Sessions = [] };
                }

                throw new InvalidOperationException(operation);
            }
        };

        var store = new LocalePreferenceStore(_directory);
        var (actions, daemon) = Services(bridge);

        var bodyResult = Capture(() => CliLocale.Invoke(
            ["request", "send", "http://127.0.0.1/test", "--method", "POST", "--body", "@literal-at-body", "--json"],
            actions, daemon, store));
        Assert.Equal(0, bodyResult.Code);
        Assert.Equal(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("@literal-at-body")), capturedBodyBase64);

        // An @-prefixed token pointing to an existing file must remain literal data rather than expanding file contents.
        var existingFileToken = "@" + secretFile;
        var filterResult = Capture(() => CliLocale.Invoke(
            ["sessions", "list", "--url", existingFileToken, "--json"],
            actions, daemon, store));
        Assert.Equal(0, filterResult.Code);
        Assert.Equal(existingFileToken, capturedUrlFilter);

        // Both primary and English JSON diagnostic reparse paths must keep response-file expansion disabled.
        var malformedJson = Capture(() => CliLocale.Invoke(
            ["sessions", "list", existingFileToken, "--json"],
            actions, daemon, store));
        Assert.Equal(ExitCodes.Usage, malformedJson.Code);
        Assert.Empty(malformedJson.Output);
        using var errorDoc = System.Text.Json.JsonDocument.Parse(malformedJson.Error);
        var errorMessage = errorDoc.RootElement.GetProperty("error").GetProperty("message").GetString();
        Assert.NotNull(errorMessage);
        Assert.Contains(existingFileToken, errorMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("--unknown-expanded-option", errorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void WebSocketFileJsonExcludesCapturedPayloadAndDetectsTotalLengthDrift()
    {
        Directory.CreateDirectory(_directory);
        var singleOut = Path.Combine(_directory, "ws-single.bin");
        var multiOut = Path.Combine(_directory, "ws-multi.bin");
        var driftOut = Path.Combine(_directory, "ws-drift.bin");
        var secretSingle = "SECRET_WS_SINGLE_PAYLOAD";
        var secretChunk1 = "SECRET_CHUNK_ONE_";
        var secretChunk2 = "SECRET_CHUNK_TWO";
        var singleBytes = System.Text.Encoding.UTF8.GetBytes(secretSingle);
        var chunk1Bytes = System.Text.Encoding.UTF8.GetBytes(secretChunk1);
        var chunk2Bytes = System.Text.Encoding.UTF8.GetBytes(secretChunk2);
        var multiTotal = chunk1Bytes.Length + chunk2Bytes.Length;

        var bridge = new TestBridgeClient
        {
            Handler = (operation, payload) =>
            {
                Assert.Equal(Operations.GetWebSocketMessage, operation);
                var req = Assert.IsType<GetWebSocketMessageRequest>(payload);
                if (req.MessageId == 1)
                {
                    return new WebSocketMessageChunk
                    {
                        SessionId = 42,
                        MessageId = 1,
                        Direction = WebSocketDirections.Received,
                        Opcode = "Text",
                        IsFinal = true,
                        Offset = 0,
                        BytesReturned = singleBytes.Length,
                        TotalBytes = singleBytes.Length,
                        EndOfMessage = true,
                        Base64Data = Convert.ToBase64String(singleBytes),
                        TimestampUtc = "2026-12-14T06:00:00Z"
                    };
                }

                if (req.MessageId == 2)
                {
                    return req.Offset == 0
                        ? new WebSocketMessageChunk
                        {
                            SessionId = 42,
                            MessageId = 2,
                            Direction = WebSocketDirections.Sent,
                            Opcode = "Binary",
                            IsFinal = true,
                            Offset = 0,
                            BytesReturned = chunk1Bytes.Length,
                            TotalBytes = multiTotal,
                            EndOfMessage = false,
                            Base64Data = Convert.ToBase64String(chunk1Bytes),
                            TimestampUtc = "2026-12-14T06:00:01Z"
                        }
                        : new WebSocketMessageChunk
                        {
                            SessionId = 42,
                            MessageId = 2,
                            Direction = WebSocketDirections.Sent,
                            Opcode = "Binary",
                            IsFinal = true,
                            Offset = chunk1Bytes.Length,
                            BytesReturned = chunk2Bytes.Length,
                            TotalBytes = multiTotal,
                            EndOfMessage = true,
                            Base64Data = Convert.ToBase64String(chunk2Bytes),
                            TimestampUtc = "2026-12-14T06:00:01Z"
                        };
                }

                // MessageId == 3 simulates mid-stream TotalBytes drift between chunks.
                return req.Offset == 0
                    ? new WebSocketMessageChunk
                    {
                        SessionId = 42,
                        MessageId = 3,
                        Direction = WebSocketDirections.Received,
                        Opcode = "Text",
                        IsFinal = true,
                        Offset = 0,
                        BytesReturned = 2,
                        TotalBytes = 4,
                        EndOfMessage = false,
                        Base64Data = Convert.ToBase64String("ab"u8.ToArray())
                    }
                    : new WebSocketMessageChunk
                    {
                        SessionId = 42,
                        MessageId = 3,
                        Direction = WebSocketDirections.Received,
                        Opcode = "Text",
                        IsFinal = true,
                        Offset = 2,
                        BytesReturned = 3,
                        TotalBytes = 5,
                        EndOfMessage = true,
                        Base64Data = Convert.ToBase64String("cde"u8.ToArray())
                    };
            }
        };

        var store = new LocalePreferenceStore(_directory);
        var (actions, daemon) = Services(bridge);

        var singleResult = Capture(() => CliLocale.Invoke(
            ["sessions", "websocket", "42", "get", "1", "--output", singleOut, "--json"],
            actions, daemon, store));
        Assert.Equal(0, singleResult.Code);
        Assert.Equal(secretSingle, File.ReadAllText(singleOut));
        Assert.DoesNotContain("base64Data", singleResult.Output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Convert.ToBase64String(singleBytes), singleResult.Output, StringComparison.Ordinal);
        Assert.DoesNotContain(secretSingle, singleResult.Output, StringComparison.Ordinal);

        var multiResult = Capture(() => CliLocale.Invoke(
            ["sessions", "websocket", "42", "get", "2", "--output", multiOut, "--json"],
            actions, daemon, store));
        Assert.Equal(0, multiResult.Code);
        Assert.Equal(secretChunk1 + secretChunk2, File.ReadAllText(multiOut));
        Assert.DoesNotContain("base64Data", multiResult.Output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Convert.ToBase64String(chunk2Bytes), multiResult.Output, StringComparison.Ordinal);
        Assert.DoesNotContain(secretChunk2, multiResult.Output, StringComparison.Ordinal);

        var driftResult = Capture(() => CliLocale.Invoke(
            ["sessions", "websocket", "42", "get", "3", "--output", driftOut, "--json"],
            actions, daemon, store));
        Assert.NotEqual(0, driftResult.Code);
        Assert.False(File.Exists(driftOut));
    }

    [Fact]
    public void CurlMetadataAndBinaryRepresentabilityFailuresReturnInvalidRequestExitCode()
    {
        Directory.CreateDirectory(_directory);
        var outPath = Path.Combine(_directory, "bad-curl.sh");
        var store = new LocalePreferenceStore(_directory);

        var cases = new (SessionDetails Details, byte[] Body)[]
        {
            (new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "CONNECT", Url = "https://example.test:443" }, RequestHeaders = [] }, []),
            (new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "GET", Url = "https://example.test/" }, RequestHeaders = [new HeaderDto { Name = "X-Space", Value = " " }] }, []),
            (new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "POST", Url = "https://example.test/", RequestBodyBytes = 3 }, RequestHeaders = [] }, [65, 0, 66])
        };

        foreach (var (details, body) in cases)
        {
            var bridge = new TestBridgeClient
            {
                Handler = (operation, _) => operation switch
                {
                    Operations.GetSessionDetails => details,
                    Operations.GetSessionBody => new SessionBodyChunk
                    {
                        SessionId = 1,
                        Direction = BodyDirections.Request,
                        Offset = 0,
                        BytesReturned = body.Length,
                        TotalBytes = body.Length,
                        EndOfBody = true,
                        Base64Data = Convert.ToBase64String(body)
                    },
                    _ => throw new InvalidOperationException(operation)
                }
            };
            var (actions, daemon) = Services(bridge);
            var result = Capture(() => CliLocale.Invoke(
                ["sessions", "export", "1", "--format", "curl", "--output", outPath, "--json"],
                actions, daemon, store));
            Assert.Equal(ExitCodes.Usage, result.Code);
            Assert.Empty(result.Output);
            using var doc = System.Text.Json.JsonDocument.Parse(result.Error);
            Assert.Equal(ErrorCodes.InvalidRequest, doc.RootElement.GetProperty("error").GetProperty("code").GetString());
            Assert.False(File.Exists(outPath));
        }
    }

    private (CliActions Actions, DaemonClient Daemon) Services(TestBridgeClient? bridge = null)
    {
        bridge ??= new TestBridgeClient();
        var environment = new FiddlerEnvironment();
        var configuration = new ConfigStore(_directory);
        var actions = new CliActions(bridge, new BridgeInstaller(environment), configuration, environment,
            new StatusService(bridge, environment));
        var daemon = new DaemonClient(Path.Combine(_directory, "must-not-launch.exe"),
            "fiddler-classic-cli.locale-tests." + Guid.NewGuid().ToString("N"),
            TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        return (actions, daemon);
    }

    private static (int Code, string Output, string Error) Capture(Func<int> action)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            return (action(), output.ToString(), error.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    public void Dispose()
    {
        ResourceText.Locale = _originalLocale;
        CultureInfo.CurrentUICulture = _originalUiCulture;
        CultureInfo.CurrentCulture = _originalCulture;
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
