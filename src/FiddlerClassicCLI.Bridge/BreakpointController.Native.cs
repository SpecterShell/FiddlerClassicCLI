// Defines internal breakpoint state records, test seams, and native Fiddler session/hook adapters.
using System.Reflection;
using System.Runtime.CompilerServices;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BreakpointController
{
    private sealed class ArmEntry
    {
        public ArmEntry(BreakpointArmDto dto)
        {
            Dto = dto;
        }

        public BreakpointArmDto Dto { get; }
    }

    private sealed class ArmedSessionState
    {
        public WeakReference<IBreakpointSession> SessionRef { get; set; } = null!;
        public bool RequestArmed { get; set; }
        public bool ResponseArmed { get; set; }
    }

    private sealed class PendingEntry
    {
        public string BreakpointId { get; set; } = string.Empty;
        public long Sequence { get; set; }
        public IBreakpointSession Session { get; set; } = null!;
        public string Stage { get; set; } = string.Empty;
        public string? ArmId { get; set; }
        public bool IsManaged { get; set; }
        public bool CompletionRequested { get; set; }
        public DateTime PausedAtUtc { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
    }

    internal enum BreakpointSessionState
    {
        Other,
        HandTamperRequest,
        HandTamperResponse,
        Done,
        Aborted
    }

    internal interface IBreakpointHeaders
    {
        int Count { get; }
        string GetName(int index);
        string GetValue(int index);
        string? GetFirst(string name);
        string? StatusDescription { get; }
        void SetStatus(int statusCode, string description);
        void Remove(string name);
        void Add(string name, string value);
    }

    internal interface IBreakpointSession
    {
        int Id { get; }
        BreakpointSessionState State { get; }
        string StateName { get; }
        string? RequestMethod { get; set; }
        string? Hostname { get; }
        string? FullUrl { get; set; }
        string? LocalProcess { get; }
        int ResponseCode { get; }
        IBreakpointHeaders? RequestHeaders { get; }
        IBreakpointHeaders? ResponseHeaders { get; }
        byte[]? RequestBodyBytes { get; }
        byte[]? ResponseBodyBytes { get; }
        byte[] RequestBody { set; }
        byte[] ResponseBody { set; }
        string? GetFlag(string name);
        void SetFlag(string name, string value);
        void RemoveFlag(string name);
        void ThreadResume();
        void Abort(MethodInfo abortMethod);
    }

    private sealed class FiddlerBreakpointHeaders : IBreakpointHeaders
    {
        private readonly HTTPHeaders _headers;
        private readonly HTTPResponseHeaders? _responseHeaders;

        public FiddlerBreakpointHeaders(HTTPHeaders headers)
        {
            _headers = headers;
            _responseHeaders = headers as HTTPResponseHeaders;
        }

        public int Count => _headers.Count();
        public string GetName(int index) => _headers[index].Name;
        public string GetValue(int index) => _headers[index].Value;
        public string? GetFirst(string name) => _headers[name];
        public string? StatusDescription => _responseHeaders?.StatusDescription;
        public void SetStatus(int statusCode, string description) => _responseHeaders?.SetStatus(statusCode, description);
        public void Remove(string name) => _headers.Remove(name);
        public void Add(string name, string value) => _headers.Add(name, value);
    }

    private sealed class NativeFiddlerHooks
    {
        private readonly BreakpointController _controller;
        private readonly EventHandler<StateChangeEventArgs> _stateChangedHandler;
        // Bind adapter lifetime to native Session so weak references in _armedSessions never pin abandoned sessions.
        private readonly ConditionalWeakTable<Session, FiddlerBreakpointSession> _sessionAdapters = new ConditionalWeakTable<Session, FiddlerBreakpointSession>();

        public NativeFiddlerHooks(BreakpointController controller)
        {
            _controller = controller;
            _stateChangedHandler = OnStateChanged;
        }

        private FiddlerBreakpointSession Wrap(Session session)
        {
            return _sessionAdapters.GetValue(session, static target => new FiddlerBreakpointSession(target));
        }

        public void Subscribe()
        {
            FiddlerApplication.RequestHeadersAvailable += OnRequestHeadersAvailable;
            FiddlerApplication.ResponseHeadersAvailable += OnResponseHeadersAvailable;
            FiddlerApplication.AfterSessionComplete += OnAfterSessionComplete;
        }

        public void Unsubscribe()
        {
            FiddlerApplication.RequestHeadersAvailable -= OnRequestHeadersAvailable;
            FiddlerApplication.ResponseHeadersAvailable -= OnResponseHeadersAvailable;
            FiddlerApplication.AfterSessionComplete -= OnAfterSessionComplete;
        }

        public void DetachAll(HashSet<int> trackedIds)
        {
            var sessions = FiddlerApplication.UI.GetAllSessions();
            foreach (var session in sessions)
            {
                if (trackedIds.Contains(session.id))
                {
                    session.OnStateChanged -= _stateChangedHandler;
                    var wrapped = Wrap(session);
                    // Verify current ownership before removing native break flags or resuming on unload
                    // so another component's replacement breakpoint is never cancelled.
                    if (!string.IsNullOrEmpty(session[RequestArmFlag]))
                    {
                        if (session.state == SessionStates.HandTamperRequest)
                        {
                            if (OwnsOrPreservedBreakFlag(wrapped, "x-breakrequest")
                                && _controller.TryMarkUnloadResumed(session.id, BreakpointStages.Request))
                            {
                                _controller.TryResumeDuringUnload(wrapped);
                            }
                        }
                        else if (OwnsBreakFlag(wrapped, "x-breakrequest"))
                        {
                            session.oFlags.Remove("x-breakrequest");
                        }
                    }

                    if (!string.IsNullOrEmpty(session[ResponseArmFlag]))
                    {
                        if (session.state == SessionStates.HandTamperResponse)
                        {
                            if (OwnsOrPreservedBreakFlag(wrapped, "x-breakresponse")
                                && _controller.TryMarkUnloadResumed(session.id, BreakpointStages.Response))
                            {
                                _controller.TryResumeDuringUnload(wrapped);
                            }
                        }
                        else if (OwnsBreakFlag(wrapped, "x-breakresponse"))
                        {
                            session.oFlags.Remove("x-breakresponse");
                        }
                    }
                }
            }
        }

        // Fiddler's proxy pipeline requires synchronous flag assignment inside header callbacks;
        // marshaling onto the UI thread here can deadlock when the UI waits on traffic threads.
        private void OnRequestHeadersAvailable(Session session)
        {
            AttachStateTracking(session);
            _controller.TryArmSession(Wrap(session), BreakpointStages.Request);
        }

        private void OnResponseHeadersAvailable(Session session)
        {
            AttachStateTracking(session);
            _controller.TryArmSession(Wrap(session), BreakpointStages.Response);
        }

        private void OnAfterSessionComplete(Session session)
        {
            if (_controller.EndTrackingSession(session.id))
            {
                session.OnStateChanged -= _stateChangedHandler;
            }
        }

        private void OnStateChanged(object? sender, StateChangeEventArgs arguments)
        {
            if (sender is not Session session)
            {
                return;
            }

            _controller.HandleStateChanged(
                Wrap(session),
                MapState(arguments.oldState),
                MapState(arguments.newState),
                () => session.OnStateChanged -= _stateChangedHandler);
        }

        private void AttachStateTracking(Session session)
        {
            lock (_controller._gate)
            {
                if (!_controller.TryBeginTrackingSessionLocked(session.id))
                {
                    return;
                }

                // Subscribe while holding _gate so concurrent disposal cannot miss detaching this session.
                session.OnStateChanged += _stateChangedHandler;
            }
        }
    }

    private sealed class FiddlerBreakpointSession : IBreakpointSession
    {
        private readonly Session _session;

        public FiddlerBreakpointSession(Session session)
        {
            _session = session;
        }

        public int Id => _session.id;
        public BreakpointSessionState State => MapState(_session.state);
        public string StateName => _session.state.ToString();
        public string? RequestMethod { get => _session.RequestMethod; set => _session.RequestMethod = value; }
        public string? Hostname => _session.hostname;
        public string? FullUrl { get => _session.fullUrl; set => _session.fullUrl = value; }
        public string? LocalProcess => _session.LocalProcess;
        public int ResponseCode => _session.responseCode;
        public IBreakpointHeaders? RequestHeaders => _session.RequestHeaders == null ? null : new FiddlerBreakpointHeaders(_session.RequestHeaders);
        public IBreakpointHeaders? ResponseHeaders => _session.ResponseHeaders == null ? null : new FiddlerBreakpointHeaders(_session.ResponseHeaders);
        public byte[]? RequestBodyBytes => _session.requestBodyBytes;
        public byte[]? ResponseBodyBytes => _session.responseBodyBytes;
        public byte[] RequestBody { set => _session.RequestBody = value; }
        public byte[] ResponseBody { set => _session.ResponseBody = value; }
        public string? GetFlag(string name) => _session[name];
        public void SetFlag(string name, string value) => _session[name] = value;
        public void RemoveFlag(string name) => _session.oFlags.Remove(name);
        public void ThreadResume() => _session.ThreadResume();
        public void Abort(MethodInfo abortMethod) => abortMethod.Invoke(_session, parameters: null);
    }
}
