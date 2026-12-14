// Builds persistent MCP HTTP service, client, and connection administration commands.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using System.Net;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

internal static class HttpAdministrationCommands
{
    /// <summary>
    /// Creates listener status and configuration commands with the existing enable/disable confirmations.
    /// </summary>
    /// <param name="administration">The shared daemon-owned HTTP administration client.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateService(
        HttpAdminClient administration,
        Option<bool> jsonOption)
    {
        var service = new Command("service", ResourceText.Current("CliHttp.HttpAdministrationCommands.ManageThePersistentDaemonOwnedMCPHTTP"));
        var status = new Command("status", ResourceText.Current("CliHttp.HttpAdministrationCommands.ShowSavedAndLiveMCPHTTPListener"));
        status.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => administration.GetServiceStatusAsync(cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteHttpServiceStatus));

        var enable = new Command("enable", ResourceText.Current("CliHttp.HttpAdministrationCommands.EnableAndStartThePersistentMCPHTTP"));
        var enableYes = new Option<bool>("--yes", "-y")
        {
            Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.AcknowledgeRemotePlaintextHTTPOrUnauthenticatedAccess")
        };
        enable.Options.Add(enableYes);
        enable.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            try
            {
                var current = await administration.GetServiceStatusAsync(cancellationToken).ConfigureAwait(false);
                var confirmed = parseResult.GetValue(enableYes);
                if (current.AuthenticationMode == HttpAuthenticationModes.None
                    || IsRemoteBinding(current.BindMode, current.BindAddresses))
                {
                    confirmed = ConfirmListenerRisk(current.AuthenticationMode, atStartup: false, confirmed);
                }

                var result = await administration.EnableServiceAsync(confirmed, cancellationToken).ConfigureAwait(false);
                CliOutput.Write(result, json, () => WriteHttpServiceStatus(result));
                return ExitCodes.Success;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });

        var disable = new Command("disable", ResourceText.Current("CliHttp.HttpAdministrationCommands.DisableThePersistentMCPHTTPListener"));
        var disableYes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.ConfirmActiveClientDisconnectionWithoutPrompting") };
        disable.Options.Add(disableYes);
        disable.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            try
            {
                var current = await administration.GetServiceStatusAsync(cancellationToken).ConfigureAwait(false);
                var confirmed = parseResult.GetValue(disableYes);
                if (current.ActiveConnectionCount > 0 && !confirmed)
                {
                    confirmed = CliOutput.Confirm(ResourceText.Current("CliHttp.HttpAdministrationCommands.DisconnectActiveMCPHTTPClientsAndDisable"), yes: false);
                    if (!confirmed)
                    {
                        return ConfirmationRequired(json);
                    }
                }

                var result = await administration.DisableServiceAsync(confirmed, cancellationToken).ConfigureAwait(false);
                CliOutput.Write(result, json, () => WriteHttpServiceStatus(result));
                return ExitCodes.Success;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });

        service.Subcommands.Add(status);
        service.Subcommands.Add(CreateConfigure(administration, jsonOption));
        service.Subcommands.Add(enable);
        service.Subcommands.Add(disable);
        return service;
    }

    /// <summary>Builds explicit listener configuration with parser validation and security confirmation.</summary>
    /// <param name="administration">The daemon-aware configuration client.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateConfigure(HttpAdminClient administration, Option<bool> jsonOption)
    {
        var configure = new Command("configure",
            ResourceText.Current("CliHttp.HttpAdministrationCommands.ConfigureMCPHTTPDisableTheServiceBefore"));
        var bind = new Option<string?>("--bind") { Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.BindModeLoopbackAllOrSelectedIPv4") };
        bind.AcceptOnlyFromAmong(HttpBindModes.Loopback, HttpBindModes.All, HttpBindModes.Selected);
        var addresses = new Option<string[]>("--address")
        {
            Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.LocalIPv4AddressToListenOnUp", HttpListenerLimits.MaximumSelectedAddresses),
            Arity = ArgumentArity.OneOrMore,
            AllowMultipleArgumentsPerToken = true
        };
        addresses.Validators.Add(result =>
        {
            if (result.Tokens.Count > HttpListenerLimits.MaximumSelectedAddresses)
                result.AddError(ResourceText.Current("CliHttp.HttpAdministrationCommands.SpecifyAtMostAddressValues", HttpListenerLimits.MaximumSelectedAddresses));
            foreach (var token in result.Tokens)
            {
                if (!HttpListenerSettings.IsUnicastAddress(token.Value))
                {
                    result.AddError(ResourceText.Current("CliHttp.HttpAdministrationCommands.EachAddressMustBeAnIPv4Unicast"));
                }
            }
        });
        var port = CreatePortOption(ResourceText.Current("CliHttp.HttpAdministrationCommands.TCPPortFrom1Through65535"));
        var startup = new Option<string?>("--startup")
        {
            Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.StartupPolicyEnabledDisabledOrLastState")
        };
        startup.AcceptOnlyFromAmong(HttpStartupModes.Enabled, HttpStartupModes.Disabled, HttpStartupModes.LastState);
        var authentication = new Option<string?>("--authentication")
        {
            Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.AuthenticationRequiredBearerTokenForAllClients")
        };
        authentication.AcceptOnlyFromAmong(
            HttpAuthenticationModes.Required, HttpAuthenticationModes.NonLoopback, HttpAuthenticationModes.None);
        foreach (var option in new[] { bind, startup, authentication })
        {
            // Required string options can consume the next flag as a value before enum validation.
            option.Validators.Add(result =>
            {
                if (!result.Implicit && (result.Tokens.Count == 0
                    || result.Tokens.Any(token => token.Value.StartsWith('-'))))
                    result.AddError(ResourceText.Current("CliHttp.HttpAdministrationCommands.OptionRequiresAValue", option.Name));
            });
        }
        var yes = new Option<bool>("--yes", "-y")
        {
            Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.AcknowledgeUnauthenticatedAccessOrAutomaticRemoteStartup")
        };
        AddOptions(configure, bind, addresses, port, startup, authentication, yes);
        configure.Validators.Add(result =>
        {
            if (!new Option[] { bind, addresses, port, startup, authentication }
                .Any(option => result.GetResult(option) is { Implicit: false }))
            {
                result.AddError(ResourceText.Current("CliHttp.HttpAdministrationCommands.SpecifyBindAddressPortStartupOrAuthentication"));
            }
            // Validate relationships from tokens so failed enum conversions remain parser errors.
            var hasAddresses = result.GetResult(addresses)?.Tokens.Count > 0;
            var mode = result.GetResult(bind)?.Tokens.FirstOrDefault()?.Value;
            if (hasAddresses && mode is not null && mode != HttpBindModes.Selected)
                result.AddError(ResourceText.Current("CliHttp.HttpAdministrationCommands.AddressRequiresSelectedBindMode"));
            if (mode == HttpBindModes.Selected && !hasAddresses)
                result.AddError(ResourceText.Current("CliHttp.HttpAdministrationCommands.BindSelectedRequiresAtLeastOneAddress"));
        });
        configure.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(async () =>
        {
            var request = new ConfigureHttpServiceRequest
            {
                BindMode = parseResult.GetValue(bind),
                BindAddresses = parseResult.GetResult(addresses) is { Implicit: false }
                    ? parseResult.GetValue(addresses) : null,
                Port = parseResult.GetValue(port),
                StartupMode = parseResult.GetValue(startup),
                AuthenticationMode = parseResult.GetValue(authentication),
                Confirm = parseResult.GetValue(yes)
            };
            var current = await administration.GetServiceStatusAsync(cancellationToken).ConfigureAwait(false);
            var authenticationMode = request.AuthenticationMode ?? current.AuthenticationMode;
            var startsEnabled = (request.StartupMode ?? current.StartupMode) == HttpStartupModes.Enabled;
            if (request.AuthenticationMode == HttpAuthenticationModes.None
                || (startsEnabled && (authenticationMode == HttpAuthenticationModes.None
                    || IsRemoteBinding(request.BindMode ?? current.BindMode, request.BindAddresses ?? current.BindAddresses))))
            {
                request.Confirm = ConfirmListenerRisk(authenticationMode, startsEnabled, request.Confirm);
            }
            return await administration.ConfigureServiceAsync(request, cancellationToken).ConfigureAwait(false);
        }, parseResult.GetValue(jsonOption), WriteHttpServiceStatus));
        return configure;
    }

    private static bool IsRemoteBinding(string mode, string[] addresses) => mode == HttpBindModes.All
        || (mode == HttpBindModes.Selected && addresses.Any(address =>
            !IPAddress.TryParse(address, out var parsed) || !IPAddress.IsLoopback(parsed)));

    private static bool ConfirmListenerRisk(string authenticationMode, bool atStartup, bool yes)
    {
        var key = "CliHttp.ListenerRisk." + (authenticationMode == HttpAuthenticationModes.None ? "Anonymous" : "Remote")
            + (atStartup ? "Startup" : string.Empty);
        if (!CliOutput.Confirm(ResourceText.Current(key + "Prompt"), yes))
        {
            throw ResourceErrors.Attach(new HttpAdministrationException(ErrorCodes.ConfirmationRequired,
                ResourceText.English(key + "Confirmation")), key + "Confirmation");
        }
        return true;
    }

    /// <summary>
    /// Creates client authorization and confirmed revocation commands without exposing tokens in listings.
    /// </summary>
    /// <param name="administration">The shared daemon-owned HTTP administration client.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateClients(
        HttpAdminClient administration,
        Option<bool> jsonOption)
    {
        var clients = new Command("clients", ResourceText.Current("CliHttp.HttpAdministrationCommands.AuthorizeAndDeauthorizeMCPHTTPClients"));
        var list = new Command("list", ResourceText.Current("CliHttp.HttpAdministrationCommands.ListAuthorizedClientsWithoutTokenMaterial"));
        list.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => administration.ListClientsAsync(cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteHttpClients));

        var authorize = new Command("authorize", ResourceText.Current("CliHttp.HttpAdministrationCommands.AuthorizeANamedClientAndPrintIts"));
        var name = new Option<string>("--name") { Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.UniqueClientName1To64Characters"), Required = true };
        authorize.Options.Add(name);
        authorize.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => administration.AuthorizeClientAsync(parseResult.GetRequiredValue(name), cancellationToken),
            parseResult.GetValue(jsonOption),
            result =>
            {
                Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.Authorized", CliTerminalText.Sanitize(result.Client.Name), CliTerminalText.Sanitize(result.Client.ClientId)));
                Console.WriteLine(result.Token);
                Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.CopyThisTokenNowItCannotBe"));
            }));

        var deauthorize = new Command("deauthorize", ResourceText.Current("CliHttp.HttpAdministrationCommands.RevokeANamedClientOrRotateThe"));
        var clientId = new Argument<string>("client-id") { Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.ClientIDReturnedByMcpClientsList") };
        var yes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("Cli.ConfirmWithoutPrompting") };
        deauthorize.Arguments.Add(clientId);
        deauthorize.Options.Add(yes);
        deauthorize.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            if (!CliOutput.Confirm(
                    ResourceText.Current("CliHttp.HttpAdministrationCommands.DeauthorizeThisClientActiveRequestsMayAlready"),
                    parseResult.GetValue(yes)))
            {
                return Task.FromResult(ConfirmationRequired(json));
            }

            return CliOutput.RunAsync(
                () => administration.DeauthorizeClientAsync(
                    parseResult.GetRequiredValue(clientId),
                    confirm: true,
                    cancellationToken),
                json,
                result => Console.WriteLine(
                    result.DefaultTokenRotated
                        ? ResourceText.Current("CliHttp.HttpAdministrationCommands.RotatedTheDefaultCLITokenAndDisconnected")
                        : ResourceText.Current("CliHttp.HttpAdministrationCommands.DeauthorizedAndDisconnectedConnectionS", result.ClientId, result.DisconnectedConnectionCount)));
        });

        clients.Subcommands.Add(list);
        clients.Subcommands.Add(authorize);
        clients.Subcommands.Add(deauthorize);
        return clients;
    }

    /// <summary>
    /// Creates connection inspection and confirmed disconnection commands.
    /// </summary>
    /// <param name="administration">The shared daemon-owned HTTP administration client.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateConnections(
        HttpAdminClient administration,
        Option<bool> jsonOption)
    {
        var connections = new Command("connections", ResourceText.Current("CliHttp.HttpAdministrationCommands.InspectOrDisconnectActiveMCPHTTPTransports"));
        var list = new Command("list", ResourceText.Current("CliHttp.HttpAdministrationCommands.ListActiveMCPHTTPConnections"));
        list.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => administration.ListConnectionsAsync(cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteHttpConnections));

        var disconnect = new Command("disconnect", ResourceText.Current("CliHttp.HttpAdministrationCommands.AbortOneActiveMCPHTTPConnection"));
        var connectionId = new Argument<string>("connection-id") { Description = ResourceText.Current("CliHttp.HttpAdministrationCommands.ConnectionIDReturnedByMcpConnectionsList") };
        var yes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("Cli.ConfirmWithoutPrompting") };
        disconnect.Arguments.Add(connectionId);
        disconnect.Options.Add(yes);
        disconnect.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            if (!CliOutput.Confirm(
                    ResourceText.Current("CliHttp.HttpAdministrationCommands.DisconnectThisMCPHTTPConnectionAnActive"),
                    parseResult.GetValue(yes)))
            {
                return Task.FromResult(ConfirmationRequired(json));
            }

            return CliOutput.RunAsync(
                () => administration.DisconnectAsync(
                    parseResult.GetRequiredValue(connectionId),
                    confirm: true,
                    cancellationToken),
                json,
                result => Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.Disconnected", result.ConnectionId)));
        });

        connections.Subcommands.Add(list);
        connections.Subcommands.Add(disconnect);
        return connections;
    }

    private static void WriteHttpServiceStatus(HttpServiceStatus status)
    {
        Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.MCPHTTPEnabled", status.Enabled));
        Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.MCPHTTPRunning", status.Running));
        Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.StartupPolicy", status.StartupMode));
        var authentication = status.AuthenticationMode switch
        {
            HttpAuthenticationModes.Required => ResourceText.Current("CliHttp.HttpAdministrationCommands.RequiredBearerTokenForAllClients"),
            HttpAuthenticationModes.NonLoopback => ResourceText.Current("CliHttp.HttpAdministrationCommands.NonLoopbackBearerTokenRequiredOutsideLoopback"),
            HttpAuthenticationModes.None => ResourceText.Current("CliHttp.HttpAdministrationCommands.NoneUnauthenticatedAccess"),
            _ => status.AuthenticationMode
        };
        Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.Authentication", authentication));
        Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.Bind", status.BindAddress, status.Port, status.BindMode));
        foreach (var endpoint in status.Endpoints)
            Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.ListenerEndpoint", endpoint));
        if (!string.IsNullOrEmpty(status.LoopbackEndpoint))
            Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.LoopbackEndpoint", status.LoopbackEndpoint));
        if (status.BindMode == HttpBindModes.All)
        {
            foreach (var endpoint in (status.LanEndpoints ?? Array.Empty<string>()).Take(8))
                Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.LANEndpointHint", endpoint));
            Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.LANHintsAreLocalAdapterAddressesCheck"));
        }
        foreach (var address in status.AvailableInterfaces)
            Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.AvailableInterface", CliTerminalText.Sanitize(address.Address), CliTerminalText.Sanitize(address.AdapterName)));
        Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.ActiveConnections", status.ActiveConnectionCount));
        if (!string.IsNullOrWhiteSpace(status.LastError))
        {
            Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.LastError",
                CliTerminalText.Sanitize(status.LastErrorInfo is null ? status.LastError : ResourceErrors.Localize(status.LastErrorInfo, ResourceText.Locale))));
        }
    }

    private static void WriteHttpClients(ListHttpClientsResponse response)
    {
        Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.AuthorizedClients", response.Clients.Count));
        CliTableRenderer.WriteTable(
            [
                new CliTableColumn(ResourceText.Current("Cli.Column.ID"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.ACTIVE"), RightAlign: true, NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.LASTSEEN"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.NAME"))
            ],
            response.Clients.Select(client => (IReadOnlyList<string>)
            [
                client.ClientId,
                client.ActiveConnectionCount.ToString(),
                client.LastSeenAtUtc ?? "-",
                client.Name
            ]));
    }

    private static void WriteHttpConnections(ListHttpConnectionsResponse response)
    {
        Console.WriteLine(ResourceText.Current("CliHttp.HttpAdministrationCommands.ActiveConnections2", response.Connections.Count));
        CliTableRenderer.WriteTable(
            [
                new CliTableColumn(ResourceText.Current("Cli.Column.STATE"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.ACTIVE"), RightAlign: true, NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.REQUESTS"), RightAlign: true, NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.REMOTE"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.ID"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.CLIENTS"))
            ],
            response.Connections.Select(connection => (IReadOnlyList<string>)
            [
                connection.AuthorizationState,
                connection.ActiveRequestCount.ToString(),
                connection.TotalRequestCount.ToString(),
                connection.RemoteEndpoint,
                connection.ConnectionId,
                connection.ClientNames.Length > 0 ? string.Join(", ", connection.ClientNames) : "-"
            ]));
    }
}
