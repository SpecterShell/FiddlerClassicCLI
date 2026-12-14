// Hosts the current-user named pipe that exposes bridge operations from Fiddler Classic.
using FiddlerClassicCLI.Localization;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Web.Script.Serialization;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.Storage.FileSystem;
using Windows.Win32.System.Pipes;
using FiddlerClassicCLI.Protocol;
using Microsoft.Win32.SafeHandles;

namespace FiddlerClassicCLI.Bridge;

internal sealed class BridgeServer : IDisposable
{
    private readonly Func<BridgeRequest, BridgeResponse> _dispatch;
    private readonly Action<string> _log;
    private readonly string _pipeName;
    private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();
    private readonly ConcurrentDictionary<int, NamedPipeServerStream> _connections =
        new ConcurrentDictionary<int, NamedPipeServerStream>();
    private readonly object _listenerLock = new object();
    private readonly object _pipeInstanceLock = new object();
    private readonly PipeSecurity _pipeSecurity;
    private NamedPipeServerStream? _listener;
    private Task? _acceptLoop;
    private int _nextConnectionId;
    private int _livePipeInstances;
    private bool _disposed;
    private BridgePipeStatus _status;

    /// <summary>
    /// Creates a server that dispatches operations through the production bridge dispatcher.
    /// </summary>
    /// <param name="dispatcher">The operation dispatcher bound to Fiddler state.</param>
    public BridgeServer(BridgeDispatcher dispatcher)
        : this(
            (dispatcher ?? throw new ArgumentNullException(nameof(dispatcher))).Dispatch,
            message => Fiddler.FiddlerApplication.Log.LogString(message),
            PipeNames.ForCurrentUser())
    {
    }

    /// <summary>
    /// Creates a server with injected dispatch and logging delegates for isolated execution.
    /// </summary>
    /// <param name="dispatch">Handles deserialized bridge requests.</param>
    /// <param name="log">Receives listener and connection failures.</param>
    /// <param name="pipeName">The current-user pipe name to bind.</param>
    internal BridgeServer(Func<BridgeRequest, BridgeResponse> dispatch, Action<string> log, string pipeName)
    {
        _dispatch = dispatch ?? throw new ArgumentNullException(nameof(dispatch));
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _pipeName = string.IsNullOrWhiteSpace(pipeName) ? throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("BridgeErrors.BridgeServer.Initialize.APipeNameIsRequired"), nameof(pipeName)), "BridgeErrors.BridgeServer.Initialize.APipeNameIsRequired") : pipeName;
        _pipeSecurity = CreateCurrentUserPipeSecurity();
        _status = new BridgePipeStatus(_pipeName, BridgeListenerState.Stopped);
    }

    internal BridgePipeStatus Status
    {
        get { lock (_listenerLock) { return _status; } }
    }

    /// <summary>
    /// Starts the accept loop once and returns immediately.
    /// </summary>
    public void Start()
    {
        ThrowIfDisposed();
        if (_acceptLoop != null)
        {
            return;
        }

        SetStatus(BridgeListenerState.Starting);
        var cancellationToken = _shutdown.Token;
        _acceptLoop = Task.Run(() => AcceptLoopAsync(cancellationToken));
    }

    /// <summary>
    /// Stops acceptance and closes the listener and all active client connections.
    /// </summary>
    public void Dispose()
    {
        NamedPipeServerStream? listener;
        NamedPipeServerStream[] activeConnections;
        lock (_listenerLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _status = new BridgePipeStatus(_pipeName, BridgeListenerState.Stopped);
            listener = _listener;
            _listener = null;
            activeConnections = _connections.Values.ToArray();
            _connections.Clear();
        }

        try
        {
            _shutdown.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        DisposePipeSafely(listener);
        foreach (var connection in activeConnections)
        {
            DisposePipeSafely(connection);
        }

        _shutdown.Dispose();
    }

    /// <summary>
    /// Creates secured pipe instances and hands connected clients to independent handlers.
    /// </summary>
    /// <param name="cancellationToken">Stops listener creation and retry delays.</param>
    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        NamedPipeServerStream? pendingListener = null;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                NamedPipeServerStream? listener = pendingListener;
                pendingListener = null;
                try
                {
                    if (listener == null)
                    {
                        listener = CreatePipeCoordinated();
                    }

                    lock (_listenerLock)
                    {
                        if (_disposed)
                        {
                            return;
                        }
                        _listener = listener;
                        _status = new BridgePipeStatus(_pipeName, BridgeListenerState.Listening);
                    }

                    await listener.WaitForConnectionAsync().ConfigureAwait(false);

                    // Create the next pipe instance before releasing the connected pipe so the pipe
                    // namespace never drops to zero instances between requests.
                    NamedPipeServerStream? replacement = null;
                    if (!cancellationToken.IsCancellationRequested && !IsDisposed())
                    {
                        replacement = CreatePipeCoordinated();
                    }

                    int connectionId;
                    NamedPipeServerStream connection;
                    lock (_listenerLock)
                    {
                        if (ReferenceEquals(_listener, listener))
                        {
                            _listener = null;
                        }

                        if (_disposed || cancellationToken.IsCancellationRequested)
                        {
                            // Dispose both streams in finally; never register a connection after shutdown began.
                            ReleasePipeInstance(replacement);
                            return;
                        }

                        connectionId = Interlocked.Increment(ref _nextConnectionId);
                        connection = listener;
                        _connections[connectionId] = connection;
                        listener = null;
                        pendingListener = replacement;
                        _listener = replacement;
                    }

                    _ = Task.Run(() => HandleConnectionAsync(connectionId, connection, cancellationToken));
                }
                catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (IOException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    SetStatus(BridgeListenerState.Retrying, $"{exception.GetType().Name} (0x{exception.HResult:X8})");
                    _log($"[FiddlerClassicCLI] Pipe listener error: {exception.GetType().FullName} (0x{exception.HResult:X8}).");
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        await Task.Delay(250, cancellationToken).ConfigureAwait(false);
                    }
                }
                finally
                {
                    lock (_listenerLock)
                    {
                        if (ReferenceEquals(_listener, listener))
                        {
                            _listener = null;
                        }
                    }
                    ReleasePipeInstance(listener);
                }
            }
        }
        finally
        {
            lock (_listenerLock)
            {
                if (ReferenceEquals(_listener, pendingListener))
                {
                    _listener = null;
                }
            }
            ReleasePipeInstance(pendingListener);
        }
    }

    /// <summary>
    /// Processes framed requests sequentially for one connection until EOF, cancellation, or transport failure.
    /// </summary>
    /// <param name="connectionId">The server-local ID used to track the active connection.</param>
    /// <param name="connection">The connected named-pipe stream.</param>
    /// <param name="cancellationToken">Stops reads and writes during server shutdown.</param>
    private async Task HandleConnectionAsync(
        int connectionId,
        NamedPipeServerStream connection,
        CancellationToken cancellationToken)
    {
        var serializer = CreateSerializer();
        try
        {
            while (connection.IsConnected && !cancellationToken.IsCancellationRequested)
            {
                var requestJson = await FrameCodec.ReadAsync(connection, cancellationToken).ConfigureAwait(false);
                if (requestJson == null)
                {
                    return;
                }

                BridgeResponse response;
                BridgeRequest? request;
                try
                {
                    BridgeDispatcher.ValidateStrictJsonObject<BridgeRequest>(requestJson);
                    request = serializer.Deserialize<BridgeRequest>(requestJson);
                }
                catch (Exception)
                {
                    response = CreateErrorResponse(
                        string.Empty,
                        ErrorCodes.InvalidRequest,
                        "BridgeErrors.BridgeServer.HandleConnectionAsync.TheRequestEnvelopeWasInvalid");
                    await FrameCodec.WriteAsync(connection, serializer.Serialize(response), cancellationToken)
                        .ConfigureAwait(false);
                    continue;
                }

                if (request == null)
                {
                    response = CreateErrorResponse(
                        string.Empty,
                        ErrorCodes.InvalidRequest,
                        "BridgeErrors.BridgeServer.HandleConnectionAsync.TheRequestEnvelopeWasEmpty");
                    await FrameCodec.WriteAsync(connection, serializer.Serialize(response), cancellationToken)
                        .ConfigureAwait(false);
                    continue;
                }

                if (cancellationToken.IsCancellationRequested || IsDisposed())
                {
                    return;
                }

                try
                {
                    response = _dispatch(request);
                }
                catch (BridgeOperationException exception)
                {
                    response = new BridgeResponse
                    {
                        ProtocolVersion = ProtocolConstants.Version,
                        RequestId = request.RequestId ?? string.Empty,
                        Success = false,
                        Error = new BridgeError
                        {
                            Code = exception.Code,
                            Message = exception.Message
                        }
                    };
                    ResourceErrors.Apply(response.Error, exception);
                }
                catch (Exception exception)
                {
                    _log($"[FiddlerClassicCLI] Bridge dispatch error: {exception.GetType().FullName} (0x{exception.HResult:X8}).");
                    response = CreateErrorResponse(
                        request.RequestId ?? string.Empty,
                        ErrorCodes.Internal,
                        "Transport.BridgeOperationFailed");
                }

                await FrameCodec.WriteAsync(connection, serializer.Serialize(response), cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Exception exception)
        {
            _log($"[FiddlerClassicCLI] Pipe connection error: {exception.GetType().FullName} (0x{exception.HResult:X8}).");
        }
        finally
        {
            _connections.TryRemove(connectionId, out _);
            ReleasePipeInstance(connection);
        }
    }

    private NamedPipeServerStream CreatePipeCoordinated()
    {
        lock (_pipeInstanceLock)
        {
            var pipe = CreatePipe(firstInstance: _livePipeInstances == 0);
            _livePipeInstances++;
            return pipe;
        }
    }

    private void ReleasePipeInstance(NamedPipeServerStream? pipe)
    {
        if (pipe == null)
        {
            return;
        }

        // Dispose the native pipe handle and decrement the live counter atomically under _pipeInstanceLock
        // so recovery creation can never observe a stale non-zero count after the last handle closes.
        lock (_pipeInstanceLock)
        {
            try
            {
                DisposePipeSafely(pipe);
            }
            finally
            {
                if (_livePipeInstances > 0)
                {
                    _livePipeInstances--;
                }
            }
        }
    }

    private static BridgeResponse CreateErrorResponse(string requestId, string code, string resourceKey)
    {
        var response = new BridgeResponse
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = requestId,
            Success = false,
            Error = new BridgeError
            {
                Code = code,
                Message = ResourceText.English(resourceKey)
            }
        };
        ResourceErrors.Apply(response.Error, resourceKey);
        return response;
    }

    private static void DisposePipeSafely(NamedPipeServerStream? pipe)
    {
        if (pipe == null)
        {
            return;
        }

        try
        {
            pipe.Dispose();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private bool IsDisposed()
    {
        lock (_listenerLock)
        {
            return _disposed;
        }
    }

    /// <summary>
    /// Creates an asynchronous pipe instance whose ACL grants access only to the current user.
    /// When <paramref name="firstInstance"/> is true, fails closed if another process already owns the pipe name.
    /// </summary>
    /// <param name="firstInstance">Enforces <c>FILE_FLAG_FIRST_PIPE_INSTANCE</c> on initial creation or recovery.</param>
    private NamedPipeServerStream CreatePipe(bool firstInstance)
    {
        if (firstInstance)
        {
            return CreateFirstInstancePipe();
        }

        return new NamedPipeServerStream(
            _pipeName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            64 * 1024,
            64 * 1024,
            _pipeSecurity);
    }

    private unsafe NamedPipeServerStream CreateFirstInstancePipe()
    {
        const uint pipeUnlimitedInstances = 255;

        var descriptorBytes = _pipeSecurity.GetSecurityDescriptorBinaryForm();
        SafePipeHandle? handle = null;
        try
        {
            HANDLE rawHandle;
            int error;
            fixed (byte* descriptorPtr = descriptorBytes)
            fixed (char* pipeNamePtr = @"\\.\pipe\" + _pipeName)
            {
                var attributes = new SECURITY_ATTRIBUTES
                {
                    nLength = (uint)sizeof(SECURITY_ATTRIBUTES),
                    lpSecurityDescriptor = descriptorPtr,
                    bInheritHandle = false
                };
                rawHandle = PInvoke.CreateNamedPipe(
                    pipeNamePtr,
                    FILE_FLAGS_AND_ATTRIBUTES.PIPE_ACCESS_DUPLEX
                        | FILE_FLAGS_AND_ATTRIBUTES.FILE_FLAG_OVERLAPPED
                        | FILE_FLAGS_AND_ATTRIBUTES.FILE_FLAG_FIRST_PIPE_INSTANCE,
                    NAMED_PIPE_MODE.PIPE_TYPE_BYTE
                        | NAMED_PIPE_MODE.PIPE_READMODE_BYTE
                        | NAMED_PIPE_MODE.PIPE_WAIT,
                    pipeUnlimitedInstances,
                    64 * 1024,
                    64 * 1024,
                    0,
                    &attributes);
                error = Marshal.GetLastWin32Error();
            }

            var rawPtr = (IntPtr)rawHandle.Value;
            if (rawPtr == IntPtr.Zero || rawPtr == new IntPtr(-1))
            {
                if (error == 5)
                {
                    throw new UnauthorizedAccessException($"Access denied creating first pipe instance (0x{error:X8}).");
                }

                throw new IOException($"Could not create first pipe instance (0x{error:X8}).", new Win32Exception(error));
            }

            handle = new SafePipeHandle(rawPtr, ownsHandle: true);
            var stream = new NamedPipeServerStream(PipeDirection.InOut, isAsync: true, isConnected: false, handle);
            handle = null;
            return stream;
        }
        finally
        {
            handle?.Dispose();
        }
    }

    internal static PipeSecurity CreateCurrentUserPipeSecurity()
    {
        using var currentIdentity = WindowsIdentity.GetCurrent();
        var identity = currentIdentity.User
            ?? throw ResourceErrors.Attach(new InvalidOperationException(ResourceText.English("BridgeErrors.BridgeServer.CreatePipe.TheCurrentWindowsIdentityHasNo")), "BridgeErrors.BridgeServer.CreatePipe.TheCurrentWindowsIdentityHasNo");
        var security = new PipeSecurity();
        security.SetOwner(identity);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new PipeAccessRule(
            identity,
            PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
            AccessControlType.Allow));
        return security;
    }

    private static JavaScriptSerializer CreateSerializer()
    {
        return new JavaScriptSerializer
        {
            MaxJsonLength = ProtocolConstants.MaxFrameBytes,
            RecursionLimit = 64
        };
    }

    private void SetStatus(BridgeListenerState state, string? error = null)
    {
        lock (_listenerLock)
        {
            if (!_disposed)
            {
                _status = new BridgePipeStatus(_pipeName, state, error);
            }
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(BridgeServer));
        }
    }
}
