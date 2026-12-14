// Configures MCP stdio and reusable HTTP transports with explicit access policies.
using System.Net;
using System.Text.Json;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace FiddlerClassicCLI.Host.Mcp;

internal static class McpHost
{
    public static async Task RunStdioAsync(CancellationToken cancellationToken)
    {
        // Use an empty builder anchored to AppContext.BaseDirectory so CWD appsettings.json and
        // ambient DOTNET_* configuration cannot alter stdio logging or host services.
        var builder = Microsoft.Extensions.Hosting.Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory
        });
        ConfigureLogging(builder.Logging);
        // Suppress MCP SDK payload-bearing logs so captured traffic or tool arguments never leak to stderr.
        builder.Logging.AddFilter("ModelContextProtocol", LogLevel.None);
        RegisterServices(builder.Services);
        ConfigureTools(builder.Services
            .AddMcpServer()
            .WithStdioServerTransport());

        await builder.Build().RunAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Runs foreground loopback HTTP with its listening notice on stderr.</summary>
    /// <param name="port">The validated local listener port.</param>
    /// <param name="configStore">Supplies the current-user bearer credentials.</param>
    /// <param name="cancellationToken">Cancels startup and waits for orderly shutdown.</param>
    /// <param name="machineOutput">Keeps the notice in English for machine-facing CLI invocations.</param>
    public static async Task RunHttpAsync(int port, ConfigStore configStore, CancellationToken cancellationToken,
        bool machineOutput = false)
    {
        await using var server = await StartHttpAsync(
            IPAddress.Loopback,
            port,
            new HttpCredentialManager(configStore),
            new HttpConnectionRegistry(),
            cancellationToken).ConfigureAwait(false);
        Console.Error.WriteLine(machineOutput
            ? ResourceText.English("HostDiagnostics.McpListening", port)
            : ResourceText.Current("HostDiagnostics.McpListening", port));
        await server.WaitForShutdownAsync(cancellationToken).ConfigureAwait(false);
    }

    internal static Task<ManagedHttpServer> StartHttpAsync(
        IPAddress address,
        int port,
        IHttpCredentialProvider credentialProvider,
        HttpConnectionRegistry connections,
        CancellationToken cancellationToken)
    {
        return StartHttpAsync([address], port, credentialProvider, connections, cancellationToken);
    }

    /// <summary>Starts one HTTP service across all bindings, disposing every listener if startup fails.</summary>
    /// <param name="addresses">Local addresses to bind on the same port.</param>
    /// <param name="port">The validated TCP port shared by every endpoint.</param>
    /// <param name="credentialProvider">Credentials used only when authentication is required.</param>
    /// <param name="connections">Tracks native transports across all endpoints.</param>
    /// <param name="cancellationToken">Cancels startup.</param>
    /// <param name="authenticationMode">Selects required, non-loopback, or anonymous access.</param>
    /// <param name="beginActivity">Optional daemon operation lease, acquired only after access checks.</param>
    /// <returns>The running service, owned by the caller.</returns>
    internal static async Task<ManagedHttpServer> StartHttpAsync(
        IReadOnlyList<IPAddress> addresses,
        int port,
        IHttpCredentialProvider credentialProvider,
        HttpConnectionRegistry connections,
        CancellationToken cancellationToken,
        string authenticationMode = HttpAuthenticationModes.Required,
        Func<IDisposable?>? beginActivity = null)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        ArgumentNullException.ThrowIfNull(credentialProvider);
        ArgumentNullException.ThrowIfNull(connections);
        if (!HttpAuthenticationModes.IsValid(authenticationMode))
            throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("HostErrors.McpHost.StartHttpAsync.UnsupportedHTTPAuthenticationMode"), nameof(authenticationMode)), "HostErrors.McpHost.StartHttpAsync.UnsupportedHTTPAuthenticationMode");
        var bindings = addresses.ToArray();
        if (bindings.Length == 0 || bindings.Any(address => address is null))
        {
            throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("HostErrors.McpHost.StartHttpAsync.AtLeastOneLocalIPAddress"), nameof(addresses)), "HostErrors.McpHost.StartHttpAsync.AtLeastOneLocalIPAddress");
        }
        ConfigStore.ValidatePort(port);
        // Use an empty builder so CWD appsettings.json and ASPNETCORE_*/Kestrel__* environment variables
        // cannot inject unauthorized listeners, override request limits, or watch a user project directory.
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions
        {
            ContentRootPath = AppContext.BaseDirectory
        });
        builder.WebHost.UseKestrel(options =>
        {
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = ProtocolConstants.MaxFrameBytes;
            foreach (var address in bindings)
            {
                options.Listen(address, port, listenOptions =>
                {
                    listenOptions.Use(next => context => connections.TrackAsync(context, next));
                });
            }
        });
        builder.Services.AddRouting();
        ConfigureLogging(builder.Logging);
        // Framework request diagnostics may include URLs, headers, or tool arguments.
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.None);
        builder.Logging.AddFilter("ModelContextProtocol", LogLevel.None);
        RegisterServices(builder.Services);
        ConfigureTools(builder.Services
            .AddMcpServer()
            .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless));

        var app = builder.Build();
        app.Use((context, next) => HttpAccessPolicy.InvokeAsync(
            context, next, authenticationMode, credentialProvider, connections, beginActivity));
        app.MapMcp("/mcp");

        try
        {
            await app.StartAsync(cancellationToken).ConfigureAwait(false);
            return new ManagedHttpServer(app, connections);
        }
        catch
        {
            await app.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    internal static bool IsValidBearerValue(string? authorization, string token)
    {
        return new SingleTokenCredentialProvider(token).Authenticate(authorization) is not null;
    }

    private static void ConfigureTools(IMcpServerBuilder builder)
    {
        builder
            .WithTools<FiddlerTools>()
            .WithTools<SessionSummaryTools>()
            .WithTools<AutoResponderTools>()
            .WithTools<BreakpointTools>()
            .WithRequestFilters(filters => filters.AddCallToolFilter(next => async (context, cancellationToken) =>
            {
                try
                {
                    return await next(context, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (McpProtocolException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    return FormatToolError(exception);
                }
            }));
    }

    internal static CallToolResult FormatToolError(Exception exception)
    {
        string code;
        string message;
        switch (exception)
        {
            case BridgeClientException bridgeException:
                code = bridgeException.Code;
                message = bridgeException.Message;
                break;
            case ArgumentException argumentException:
                code = ErrorCodes.InvalidRequest;
                message = StripParameterSuffix(argumentException);
                break;
            default:
                code = ErrorCodes.Internal;
                message = "An internal error occurred while executing the tool.";
                break;
        }

        var json = JsonSerializer.Serialize(new { error = new { code, message } });
        return new CallToolResult
        {
            IsError = true,
            Content = [new TextContentBlock { Text = json }]
        };
    }

    private static string StripParameterSuffix(ArgumentException exception)
    {
        if (string.IsNullOrEmpty(exception.ParamName))
        {
            return exception.Message;
        }

        var suffix = $" (Parameter '{exception.ParamName}')";
        return exception.Message.EndsWith(suffix, StringComparison.Ordinal)
            ? exception.Message[..^suffix.Length]
            : exception.Message;
    }

    private static void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<IBridgeClient, NamedPipeBridgeClient>();
        services.AddSingleton<FiddlerEnvironment>();
        services.AddSingleton<StatusService>();
    }

    private static void ConfigureLogging(ILoggingBuilder logging)
    {
        logging.ClearProviders();
        logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
    }
}

internal sealed class ManagedHttpServer : IAsyncDisposable
{
    private readonly WebApplication _application;
    private readonly HttpConnectionRegistry _connections;
    private readonly object _lifecycleLock = new();
    private Task? _stopTask;
    private Task? _disposeTask;

    public ManagedHttpServer(WebApplication application, HttpConnectionRegistry connections)
    {
        _application = application;
        _connections = connections;
    }

    public async Task WaitForShutdownAsync(CancellationToken cancellationToken)
    {
        var shutdownSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var stoppingRegistration = _application.Lifetime.ApplicationStopping.Register(
            static state => ((TaskCompletionSource)state!).TrySetResult(),
            shutdownSignal);
        using var callerRegistration = cancellationToken.Register(
            static state => ((TaskCompletionSource)state!).TrySetResult(),
            shutdownSignal);

        try
        {
            await shutdownSignal.Task.ConfigureAwait(false);
        }
        finally
        {
            await StopAsync().ConfigureAwait(false);
        }
    }

    public Task StopAsync()
    {
        lock (_lifecycleLock)
        {
            _stopTask ??= StopCoreAsync();
            return _stopTask;
        }
    }

    public ValueTask DisposeAsync()
    {
        Task disposeTask;
        lock (_lifecycleLock)
        {
            _disposeTask ??= DisposeCoreAsync();
            disposeTask = _disposeTask;
        }

        return new ValueTask(disposeTask);
    }

    private async Task StopCoreAsync()
    {
        _connections.DisconnectAll();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            await _application.StopAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            // Owned graceful-shutdown deadline elapsed; proceed cleanly to disposal without wedging callers.
        }
    }

    private async Task DisposeCoreAsync()
    {
        try
        {
            await StopAsync().ConfigureAwait(false);
        }
        finally
        {
            await _application.DisposeAsync().ConfigureAwait(false);
        }
    }
}
