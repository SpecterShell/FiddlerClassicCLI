// Dispatches versioned bridge operations onto Fiddler Classic's UI-owned session state.
using FiddlerClassicCLI.Localization;
using System.Text;
using System.Web.Script.Serialization;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeDispatcher : IDisposable
{
    private readonly object _completionLock = new object();
    private readonly AutoResponderController _autoResponder = new AutoResponderController();
    private readonly BreakpointController _breakpoints = new BreakpointController();
    private long _completionSequence;
    private bool _disposed;

    /// <summary>
    /// Subscribes to completed-session notifications used by bounded wait operations.
    /// </summary>
    public BridgeDispatcher()
    {
        FiddlerApplication.AfterSessionComplete += OnAfterSessionComplete;
    }

    /// <summary>
    /// Validates an envelope, dispatches its operation, and converts all failures into stable bridge responses.
    /// </summary>
    /// <param name="request">The versioned request envelope received from the host.</param>
    public BridgeResponse Dispatch(BridgeRequest request)
    {
        if (request.ProtocolVersion != ProtocolConstants.Version)
        {
            return ResourceFailure(
                request.RequestId,
                ErrorCodes.ProtocolMismatch,
                "Transport.BridgeProtocolMismatch", request.ProtocolVersion, ProtocolConstants.Version);
        }

        try
        {
            object result;
            switch (request.Operation)
            {
                case Operations.GetStatus:
                    result = GetStatus();
                    break;
                case Operations.SetCapture:
                    result = SetCapture(ReadSetCapturePayload(request));
                    break;
                case Operations.ListSessions:
                    result = ListSessions(ReadPayload<ListSessionsRequest>(request));
                    break;
                case Operations.WaitForSession:
                    result = WaitForSession(ReadPayload<WaitForSessionRequest>(request));
                    break;
                case Operations.GetSessionDetails:
                    result = GetSessionDetails(ReadPayload<GetSessionDetailsRequest>(request, requirePayload: true));
                    break;
                case Operations.GetSessionBody:
                    result = GetSessionBody(ReadPayload<GetSessionBodyRequest>(request, requirePayload: true));
                    break;
                case Operations.ClearSessions:
                    result = ClearSessions(ReadPayload<ClearSessionsRequest>(request, requirePayload: true));
                    break;
                case Operations.RemoveSessions:
                    result = RemoveSessions(ReadPayload<RemoveSessionsRequest>(request, requirePayload: true));
                    break;
                case Operations.SaveSessions:
                    result = SaveSessions(ReadPayload<SaveSessionsRequest>(request, requirePayload: true));
                    break;
                case Operations.LoadSessions:
                    result = LoadSessions(ReadPayload<LoadSessionsRequest>(request, requirePayload: true));
                    break;
                case Operations.ReplaySession:
                    result = ReplaySession(ReadPayload<ReplaySessionRequest>(request, requirePayload: true));
                    break;
                case Operations.SendRequest:
                    result = SendRequest(ReadPayload<SendRequestRequest>(request, requirePayload: true));
                    break;
                case Operations.DiffSessions:
                    result = DiffSessions(ReadPayload<DiffSessionsRequest>(request, requirePayload: true));
                    break;
                case Operations.ListWebSocketMessages:
                    result = ListWebSocketMessages(ReadPayload<ListWebSocketMessagesRequest>(request, requirePayload: true));
                    break;
                case Operations.GetWebSocketMessage:
                    result = GetWebSocketMessage(ReadPayload<GetWebSocketMessageRequest>(request, requirePayload: true));
                    break;
                case Operations.GetAutoResponder:
                    result = _autoResponder.GetStatus();
                    break;
                case Operations.ConfigureAutoResponder:
                    result = _autoResponder.Configure(ReadPayload<ConfigureAutoResponderRequest>(request, requirePayload: true));
                    break;
                case Operations.ListAutoResponderRules:
                    result = _autoResponder.ListRules();
                    break;
                case Operations.AddAutoResponderRule:
                    result = _autoResponder.AddRule(ReadPayload<AddAutoResponderRuleRequest>(request, requirePayload: true));
                    break;
                case Operations.UpdateAutoResponderRule:
                    result = _autoResponder.UpdateRule(ReadPayload<UpdateAutoResponderRuleRequest>(request, requirePayload: true));
                    break;
                case Operations.MoveAutoResponderRule:
                    result = _autoResponder.MoveRule(ReadPayload<MoveAutoResponderRuleRequest>(request, requirePayload: true));
                    break;
                case Operations.RemoveAutoResponderRule:
                    result = _autoResponder.RemoveRule(ReadPayload<RemoveAutoResponderRuleRequest>(request, requirePayload: true));
                    break;
                case Operations.ClearAutoResponderRules:
                    result = _autoResponder.ClearRules(ReadPayload<ClearAutoResponderRulesRequest>(request, requirePayload: true));
                    break;
                case Operations.SaveAutoResponderRules:
                    result = _autoResponder.SaveRules(ReadPayload<SaveAutoResponderRulesRequest>(request, requirePayload: true));
                    break;
                case Operations.LoadAutoResponderRules:
                    result = _autoResponder.LoadRules(ReadPayload<LoadAutoResponderRulesRequest>(request, requirePayload: true));
                    break;
                case Operations.ListBreakpointArms:
                    result = _breakpoints.ListArms();
                    break;
                case Operations.ArmBreakpoint:
                    result = _breakpoints.Arm(ReadArmBreakpointPayload(request));
                    break;
                case Operations.DisarmBreakpoint:
                    result = _breakpoints.Disarm(ReadPayload<DisarmBreakpointRequest>(request, requirePayload: true));
                    break;
                case Operations.ListPendingBreakpoints:
                    result = _breakpoints.ListPending(ReadPayload<ListPendingBreakpointsRequest>(request));
                    break;
                case Operations.WaitForBreakpoint:
                    result = _breakpoints.Wait(ReadPayload<WaitForBreakpointRequest>(request));
                    break;
                case Operations.GetBreakpoint:
                    result = _breakpoints.Get(ReadPayload<GetBreakpointRequest>(request, requirePayload: true));
                    break;
                case Operations.UpdateBreakpoint:
                    result = _breakpoints.Update(ReadPayload<UpdateBreakpointRequest>(request, requirePayload: true));
                    break;
                case Operations.ResumeBreakpoint:
                    result = _breakpoints.Resume(ReadPayload<BreakpointActionRequest>(request, requirePayload: true));
                    break;
                case Operations.AbortBreakpoint:
                    result = _breakpoints.Abort(ReadPayload<BreakpointActionRequest>(request, requirePayload: true));
                    break;
                default:
                    throw ResourceErrors.Attach(new BridgeOperationException(
                        ErrorCodes.InvalidRequest,
                        ResourceText.English("BridgeErrors.BridgeDispatcher.Dispatch.UnknownBridgeOperation", request.Operation)), "BridgeErrors.BridgeDispatcher.Dispatch.UnknownBridgeOperation", request.Operation);
            }

            return Success(request.RequestId, result);
        }
        catch (BridgeOperationException exception)
        {
            return Failure(request.RequestId, exception.Code, exception.Message, exception);
        }
        catch (Exception exception)
        {
            FiddlerApplication.Log.LogString(
                $"[FiddlerClassicCLI] Bridge operation failed: {exception.GetType().FullName} (0x{exception.HResult:X8}).");
            return ResourceFailure(request.RequestId, ErrorCodes.Internal, "Transport.BridgeOperationFailed");
        }
    }

    /// <summary>
    /// Unsubscribes completion tracking and wakes pending waits during extension shutdown.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        FiddlerApplication.AfterSessionComplete -= OnAfterSessionComplete;
        // Wake completion waiters before native breakpoint teardown so they do not depend on UI cleanup.
        lock (_completionLock)
        {
            Monitor.PulseAll(_completionLock);
        }

        _breakpoints.Dispose();
    }

    /// <summary>
    /// Captures Fiddler, proxy, decryption, and session state from the UI thread.
    /// </summary>
    private static StatusResponse GetStatus()
    {
        return FiddlerThread.Invoke(() =>
        {
            var sessions = FiddlerApplication.UI.GetAllSessions();
            var proxy = FiddlerApplication.oProxy;
            return new StatusResponse
            {
                FiddlerInstalled = true,
                FiddlerRunning = true,
                FiddlerProcessId = System.Diagnostics.Process.GetCurrentProcess().Id,
                FiddlerVersion = FiddlerApplication.GetVersionString(),
                BridgeInstalled = true,
                BridgeConnected = true,
                BridgeVersion = typeof(BridgeExtension).Assembly.GetName().Version?.ToString(),
                IsProxyAttached = proxy != null && IsProxyAttached(proxy),
                IsListening = proxy != null && proxy.IsListening,
                ListenPort = proxy?.ListenPort,
                IsHttpsDecryptionEnabled = CONFIG.DecryptHTTPS,
                SessionCount = sessions.Length,
                CompletedSessionCount = sessions.Count(session => session.state == SessionStates.Done)
            };
        });
    }

    /// <summary>
    /// Attaches or detaches Fiddler as the system proxy on the UI thread.
    /// </summary>
    /// <param name="request">The desired proxy attachment state.</param>
    private static CaptureResponse SetCapture(SetCaptureRequest request)
    {
        return FiddlerThread.Invoke(() =>
        {
            var proxy = FiddlerApplication.oProxy
                ?? throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Unavailable, ResourceText.English("BridgeErrors.BridgeDispatcher.SetCapture.FiddlerSProxyIsNotAvailable")), "BridgeErrors.BridgeDispatcher.SetCapture.FiddlerSProxyIsNotAvailable");

            if (request.Enabled && !IsProxyAttached(proxy))
            {
                FiddlerApplication.UI.actAttachProxy();
            }
            else if (!request.Enabled && IsProxyAttached(proxy))
            {
                FiddlerApplication.UI.actDetachProxy();
            }

            return new CaptureResponse { IsProxyAttached = IsProxyAttached(proxy) };
        });
    }

#pragma warning disable CS0618 // Fiddler Classic exposes the active capture flag through this obsolete member.
    private static bool IsProxyAttached(Proxy proxy)
    {
        return proxy.IsAttached;
    }
#pragma warning restore CS0618

    /// <summary>
    /// Deserializes an operation payload using the bridge's bounded serializer settings.
    /// </summary>
    /// <typeparam name="T">The expected operation payload type.</typeparam>
    /// <param name="request">The containing bridge request envelope.</param>
    /// <param name="requirePayload">Whether an empty or whitespace payload must be rejected.</param>
    internal static T ReadPayload<T>(BridgeRequest request, bool requirePayload = false)
        where T : class, new()
    {
        if (string.IsNullOrWhiteSpace(request.PayloadJson))
        {
            if (requirePayload)
            {
                throw ResourceErrors.Attach(
                    new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasEmpty")),
                    "BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasEmpty");
            }

            return new T();
        }

        ValidateStrictJsonObject<T>(request.PayloadJson);

        T? deserialized;
        try
        {
            // JavaScriptSerializer on .NET Framework wraps FormatException/OverflowException in plain System.Exception.
            deserialized = CreateSerializer().Deserialize<T>(request.PayloadJson);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw ResourceErrors.Attach(
                new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasInvalid")),
                "BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasInvalid");
        }

        return deserialized
            ?? throw ResourceErrors.Attach(
                new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasEmpty")),
                "BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasEmpty");
    }

    /// <summary>
    /// Requires an explicit, unambiguous boolean <c>Enabled</c> property so empty or malformed payloads never detach the proxy by default.
    /// </summary>
    /// <param name="request">The capture request envelope.</param>
    internal static SetCaptureRequest ReadSetCapturePayload(BridgeRequest request)
    {
        var raw = ReadJsonObject<SetCaptureRequest>(request);
        bool? enabled = null;
        var matchedKeys = 0;
        foreach (var pair in raw)
        {
            if (!string.Equals(pair.Key, nameof(SetCaptureRequest.Enabled), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            matchedKeys++;
            if (pair.Value is not bool flag)
            {
                throw InvalidPayload();
            }

            enabled = flag;
        }

        if (matchedKeys != 1 || !enabled.HasValue)
        {
            throw InvalidPayload();
        }

        return new SetCaptureRequest { Enabled = enabled.Value };
    }

    /// <summary>
    /// Requires an explicit <c>Stage</c> property so missing or empty payloads never arm an unrestricted request breakpoint by default.
    /// </summary>
    /// <param name="request">The breakpoint-arm request envelope.</param>
    internal static ArmBreakpointRequest ReadArmBreakpointPayload(BridgeRequest request)
    {
        var raw = ReadJsonObject<ArmBreakpointRequest>(request);
        var stageKeys = 0;
        foreach (var pair in raw)
        {
            if (string.Equals(pair.Key, nameof(ArmBreakpointRequest.Stage), StringComparison.OrdinalIgnoreCase))
            {
                stageKeys++;
                if (pair.Value is not string stageValue || string.IsNullOrWhiteSpace(stageValue))
                {
                    throw InvalidPayload();
                }
            }
        }

        if (stageKeys != 1)
        {
            throw InvalidPayload();
        }

        return ReadPayload<ArmBreakpointRequest>(request, requirePayload: true);
    }

    private static IDictionary<string, object?> ReadJsonObject<T>(BridgeRequest request)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(request.PayloadJson))
        {
            throw ResourceErrors.Attach(
                new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasEmpty")),
                "BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasEmpty");
        }

        // JavaScriptSerializer collapses duplicate keys and coerces stringified primitives;
        // validate strict RFC 8259 grammar, duplicate keys, and top-level types before deserialization.
        ValidateStrictJsonObject<T>(request.PayloadJson);

        object? parsed;
        try
        {
            parsed = CreateSerializer().DeserializeObject(request.PayloadJson);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw InvalidPayload();
        }

        return parsed as IDictionary<string, object?> ?? throw InvalidPayload();
    }

    private static BridgeOperationException InvalidPayload()
    {
        return ResourceErrors.Attach(
            new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasInvalid")),
            "BridgeErrors.BridgeDispatcher.ReadPayload.TheOperationPayloadWasInvalid");
    }

    /// <summary>
    /// Creates a successful response envelope with a serialized payload.
    /// </summary>
    /// <param name="requestId">The request correlation ID.</param>
    /// <param name="payload">The operation result to serialize.</param>
    private static BridgeResponse Success(string requestId, object payload)
    {
        return new BridgeResponse
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = requestId,
            Success = true,
            PayloadJson = CreateSerializer().Serialize(payload)
        };
    }

    /// <summary>
    /// Creates a failed response envelope with a stable error code and message.
    /// </summary>
    /// <param name="requestId">The request correlation ID.</param>
    /// <param name="code">The stable bridge error code.</param>
    /// <param name="message">The actionable error message.</param>
    private static BridgeResponse Failure(string requestId, string code, string message, Exception? source = null)
    {
        var error = new BridgeError { Code = code, Message = message };
        if (source is not null) ResourceErrors.Apply(error, source);
        return new BridgeResponse
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = requestId,
            Success = false,
            Error = error
        };
    }

    private static BridgeResponse ResourceFailure(string requestId, string code, string key, params object?[] args)
    {
        var response = Failure(requestId, code, ResourceText.English(key, args));
        ResourceErrors.Apply(response.Error!, key, args);
        return response;
    }

    private static JavaScriptSerializer CreateSerializer()
    {
        return new JavaScriptSerializer
        {
            MaxJsonLength = ProtocolConstants.MaxFrameBytes,
            RecursionLimit = 64
        };
    }
}
