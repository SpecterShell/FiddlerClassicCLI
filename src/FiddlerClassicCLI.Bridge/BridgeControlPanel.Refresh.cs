// Serializes background snapshots and user operations while preserving the current view.
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeControlPanel
{
    /// <summary>Coalesces read-only refreshes and skips polling while an explicit action owns the panel.</summary>
    /// <param name="read">The full or pipe-only snapshot operation, executed on the UI context.</param>
    /// <param name="showErrors">Whether a manually requested refresh may display a failure dialog.</param>
    /// <returns>The existing refresh or a new non-overlapping refresh task.</returns>
    private Task RefreshAsync(Func<Task> read, bool showErrors = false)
    {
        if (_busy || _lifetime.IsCancellationRequested) return Task.CompletedTask;
        if (!_refreshTask.IsCompleted) return _refreshTask;
        return _refreshTask = RunRefreshAsync(read, showErrors);
    }

    private async Task RunRefreshAsync(Func<Task> read, bool showErrors)
    {
        _refreshing = true;
        SetActionButtons(!_busy);
        try { await ReportFailuresAsync(read, showErrors); }
        finally
        {
            _refreshing = false;
            if (!_lifetime.IsCancellationRequested) SetActionButtons(!_busy);
        }
    }

    /// <summary>Reads independent status sources concurrently and applies their metadata on the UI context.</summary>
    /// <returns>Completion of the snapshot, including version and pipe diagnostics on HTTP failure.</returns>
    private async Task RefreshCoreAsync()
    {
        UpdateBridgePipeStatus();
        var panelStatusTask = _client.GetPanelStatusAsync(_lifetime.Token);
        var launchTask = Task.Run(_client.ReadLaunchRecord, _lifetime.Token);
        PanelStatusSnapshot? panelStatus = null;
        try
        {
            panelStatus = await panelStatusTask;
            if (!_lifetime.IsCancellationRequested)
            {
                ApplyDaemonPipeResult(panelStatus.Daemon, panelStatus.DaemonError);
            }

            if (panelStatus.ServiceError is not null)
            {
                _lastService = null;
                _clientsAvailable = false;
                _connectionsAvailable = false;
                _clientsError = null;
                _connectionsError = null;
                await Task.WhenAll(launchTask);
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(panelStatus.ServiceError).Throw();
            }

            if (_lifetime.IsCancellationRequested)
            {
                return;
            }

            // Commit the validated service snapshot immediately so a grid failure cannot disable listener controls.
            var service = panelStatus.Service!;
            _lastService = service;
            _presentationService = service;
            _serviceFailure = null;
            _statusUnavailable = false;
            _shutdownRequested = false;
            _updatingSettings = true;
            try
            {
                if (!_settingsDirty)
                {
                    _bindMode.SelectedItem = service.BindMode;
                    _port.Value = service.Port;
                }
                _interfaces.UpdateAddresses(service.AvailableInterfaces, _settingsDirty ? _interfaces.SelectedAddresses : service.BindAddresses);
                if (!_startupDirty) _startup.SelectedItem = service.StartupMode;
                if (!_authenticationDirty) _authenticationMode.SelectedItem = _authenticationMode.Items.Cast<AuthenticationChoice>()
                    .FirstOrDefault(choice => choice.Mode == service.AuthenticationMode);
            }
            finally { _updatingSettings = false; }
            if (!_pendingEnabledChange) UpdateEnabledCheck();

            // Issue managed-HTTP list requests concurrently only after capability validation passes,
            // isolating each list failure from the validated service snapshot.
            var clientsTask = ReadOptionalAsync(() => _client.ListClientsAsync(_lifetime.Token));
            var connectionsTask = ReadOptionalAsync(() => _client.ListConnectionsAsync(_lifetime.Token));
            await Task.WhenAll(clientsTask, connectionsTask, launchTask);
            if (_lifetime.IsCancellationRequested)
            {
                return;
            }

            ApplyClientsSnapshot(clientsTask.Result);
            ApplyConnectionsSnapshot(connectionsTask.Result);

            RenderServicePresentation();
            SetActionButtons(!_busy);
        }
        catch
        {
            // Never keep mutation controls enabled from a stale snapshot after a peer mismatch or failed status read.
            _lastService = null;
            _clientsAvailable = false;
            _connectionsAvailable = false;
            if (!_lifetime.IsCancellationRequested)
            {
                _statusUnavailable = true;
            }
            throw;
        }
        finally
        {
            // HTTP failures must not leave a stale running-daemon version after a pipe check fails.
            if (!_lifetime.IsCancellationRequested)
            {
                UpdateVersionText(
                    panelStatus?.Daemon,
                    launchTask.Status == TaskStatus.RanToCompletion ? launchTask.Result : null);
            }
        }
    }

    private void ApplyClientsSnapshot(OptionalRead<ListHttpClientsResponse> outcome)
    {
        if (outcome.Error is not null)
        {
            _clientsAvailable = false;
            _clientsError = outcome.Error;
            return;
        }

        try
        {
            PopulateClients(outcome.Value!);
            _lastClients = outcome.Value!;
            _clientsAvailable = true;
            _clientsError = null;
        }
        catch (Exception exception)
        {
            _clientsAvailable = false;
            _clientsError = exception;
        }
    }

    private void ApplyConnectionsSnapshot(OptionalRead<ListHttpConnectionsResponse> outcome)
    {
        if (outcome.Error is not null)
        {
            _connectionsAvailable = false;
            _connectionsError = outcome.Error;
            return;
        }

        try
        {
            PopulateConnections(outcome.Value!);
            _lastConnections = outcome.Value!;
            _connectionsAvailable = true;
            _connectionsError = null;
        }
        catch (Exception exception)
        {
            _connectionsAvailable = false;
            _connectionsError = exception;
        }
    }

    private async Task<OptionalRead<T>> ReadOptionalAsync<T>(Func<Task<T>> read)
    {
        try
        {
            return new OptionalRead<T>(await read(), null);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new OptionalRead<T>(default, exception);
        }
    }

    private sealed class OptionalRead<T>
    {
        public OptionalRead(T? value, Exception? error)
        {
            Value = value;
            Error = error;
        }

        public T? Value { get; }
        public Exception? Error { get; }
    }

    /// <summary>Queues one explicit action after the current read. Further clicks and polls are skipped.</summary>
    /// <param name="operation">An action whose inputs were captured at click time.</param>
    private async Task RunOperationAsync(Func<Task> operation)
    {
        if (_busy || _lifetime.IsCancellationRequested)
        {
            return;
        }

        _busy = true;
        SetActionButtons(false);
        try
        {
            await _refreshTask;
            if (!_lifetime.IsCancellationRequested) await ReportFailuresAsync(operation, showErrors: true);
        }
        finally
        {
            _busy = false;
            if (!_lifetime.IsCancellationRequested)
            {
                UpdateBridgePipeStatus();
                SetActionButtons(true);
            }
        }
    }

    private async Task ReportFailuresAsync(Func<Task> operation, bool showErrors)
    {
        try { await operation(); }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception) when (_lifetime.IsCancellationRequested)
        {
            // A disposed pipe or control can finish with a non-cancellation error during unload.
        }
        catch (Exception exception) when (!_lifetime.IsCancellationRequested)
        {
            _serviceFailure = exception;
            RenderServicePresentation();
            if (showErrors)
            {
                _showError(_catalog.FormatError(exception));
            }
        }
    }

    private void PopulateClients(ListHttpClientsResponse response)
    {
        _clients.UpdateRows(response.Clients.Select(client => new object[]
        {
            client.ClientId,
            client.ClientId == "default" ? _catalog.Get("HostSettings.DefaultClientName") : client.Name,
            client.CreatedAtUtc,
            client.LastSeenAtUtc ?? string.Empty,
            client.ActiveConnectionCount
        }));
    }

    private void PopulateConnections(ListHttpConnectionsResponse response)
    {
        _connections.UpdateRows(response.Connections.Select(connection => new object[]
        {
            connection.ConnectionId,
            connection.RemoteEndpoint,
            AuthorizationText(connection.AuthorizationState),
            string.Join(", ", connection.ClientNames),
            connection.ConnectedAtUtc,
            connection.LastActivityAtUtc,
            connection.TotalRequestCount,
            connection.ActiveRequestCount
        }));
    }

    private void UpdateVersionText(DaemonStatus? daemon, HostLaunchRecord? launch)
    {
        _versionDaemon = daemon;
        _lastLaunch = launch;
        var bridgeAssembly = typeof(BridgeControlPanel).Assembly;
        var protocolAssembly = typeof(DaemonProtocol).Assembly;
        _versions.Text = string.Join(Environment.NewLine, new[]
        {
            T("FiddlerVersion", _fiddlerVersion == "unknown" ? T("UnknownVersion") : _fiddlerVersion),
            T("BridgeVersion", AssemblyVersion(bridgeAssembly)),
            T("ProtocolVersion", AssemblyVersion(protocolAssembly), ProtocolConstants.Version),
            T("ConfiguredHostVersion", launch?.HostVersion ?? T("NotConfigured")),
            T("RunningDaemonVersion", daemon?.HostVersion ?? T("UnavailableVersion"))
        });
    }

    private string AssemblyVersion(Assembly assembly)
    {
        // Read version resources without instantiating unrelated Fiddler extension attributes.
        return FileVersionInfo.GetVersionInfo(assembly.Location).ProductVersion
               ?? assembly.GetName().Version?.ToString()
               ?? T("UnknownVersion");
    }
}
