// Projects WebSocket frame metadata and copies bounded payload ranges on Fiddler's UI thread.
using FiddlerClassicCLI.Localization;
using System.Globalization;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeDispatcher
{
    /// <summary>
    /// Lists a stable page of WebSocket frame metadata without copying payload bytes.
    /// </summary>
    /// <param name="request">The tunnel session, zero-based offset, and result limit.</param>
    private static ListWebSocketMessagesResponse ListWebSocketMessages(ListWebSocketMessagesRequest request)
    {
        if (request.Offset < 0 || request.Limit < 1 || request.Limit > ProtocolConstants.MaxWebSocketMessageLimit)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BridgeDispatcher.ListWebSocketMessages.WebSocketOffsetMustBeNonNegative", ProtocolConstants.MaxWebSocketMessageLimit)), "BridgeErrors.BridgeDispatcher.ListWebSocketMessages.WebSocketOffsetMustBeNonNegative", ProtocolConstants.MaxWebSocketMessageLimit);
        }

        return FiddlerThread.Invoke(() =>
        {
            var session = FindSession(request.SessionId);
            var list = GetWebSocketMessages(session);
            return PageWebSocketMessages(list, session.id, request.Offset, request.Limit, ToWebSocketSummary);
        });
    }

    /// <summary>
    /// Copies one bounded byte range from a WebSocket frame payload.
    /// </summary>
    /// <param name="request">The session, message ID, payload offset, and bounded byte count.</param>
    private static WebSocketMessageChunk GetWebSocketMessage(GetWebSocketMessageRequest request)
    {
        if (request.Offset < 0 || request.Length < 1 || request.Length > ProtocolConstants.CliBodyChunkBytes)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BridgeDispatcher.GetWebSocketMessage.WebSocketPayloadOffsetMustBeNon", ProtocolConstants.CliBodyChunkBytes)), "BridgeErrors.BridgeDispatcher.GetWebSocketMessage.WebSocketPayloadOffsetMustBeNon", ProtocolConstants.CliBodyChunkBytes);
        }

        var snapshot = FiddlerThread.Invoke(() =>
        {
            var session = FindSession(request.SessionId);
            var list = GetWebSocketMessages(session);
            WebSocketMessage? message = null;
            lock (list)
            {
                for (var index = 0; index < list.Count; index++)
                {
                    var candidate = list[index];
                    if (candidate.ID == request.MessageId)
                    {
                        message = candidate;
                        break;
                    }
                }
            }

            if (message == null)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.NotFound,
                    ResourceText.English("BridgeErrors.BridgeDispatcher.GetWebSocketMessage.WebSocketMessageWasNotFoundIn", request.MessageId, request.SessionId)), "BridgeErrors.BridgeDispatcher.GetWebSocketMessage.WebSocketMessageWasNotFoundIn", request.MessageId, request.SessionId);
            }

            var payload = message.PayloadData ?? Array.Empty<byte>();
            if (request.Offset > payload.LongLength)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.InvalidRequest,
                    ResourceText.English("BridgeErrors.BridgeDispatcher.GetWebSocketMessage.PayloadOffsetExceedsMessageLength", request.Offset, payload.LongLength)), "BridgeErrors.BridgeDispatcher.GetWebSocketMessage.PayloadOffsetExceedsMessageLength", request.Offset, payload.LongLength);
            }

            var count = (int)Math.Min(request.Length, payload.LongLength - request.Offset);
            var chunk = new byte[count];
            if (count > 0)
            {
                Buffer.BlockCopy(payload, checked((int)request.Offset), chunk, 0, count);
            }

            return new WebSocketChunkSnapshot(
                session.id,
                message.ID,
                ToWebSocketSummary(message),
                count,
                payload.LongLength,
                chunk);
        });

        // Encode the owned payload slice off Fiddler's UI thread.
        return new WebSocketMessageChunk
        {
            SessionId = snapshot.SessionId,
            MessageId = snapshot.MessageId,
            Direction = snapshot.Summary.Direction,
            Opcode = snapshot.Summary.Opcode,
            IsFinal = snapshot.Summary.IsFinal,
            Offset = request.Offset,
            BytesReturned = snapshot.Count,
            TotalBytes = snapshot.TotalBytes,
            EndOfMessage = request.Offset + snapshot.Count >= snapshot.TotalBytes,
            Base64Data = Convert.ToBase64String(snapshot.Chunk),
            TimestampUtc = snapshot.Summary.TimestampUtc
        };
    }

    /// <summary>
    /// Reads only the requested bounded page while holding the list lock used by Fiddler's native WebSocket appender.
    /// </summary>
    internal static ListWebSocketMessagesResponse PageWebSocketMessages<T>(
        IList<T> messages,
        int sessionId,
        int offset,
        int limit,
        Func<T, WebSocketMessageSummary> project)
    {
        int total;
        List<T> page;
        lock (messages)
        {
            total = messages.Count;
            var count = offset >= total ? 0 : Math.Min(limit, total - offset);
            page = new List<T>(count);
            for (var index = 0; index < count; index++)
            {
                page.Add(messages[offset + index]);
            }
        }

        var summaries = new List<WebSocketMessageSummary>(page.Count);
        for (var index = 0; index < page.Count; index++)
        {
            summaries.Add(project(page[index]));
        }

        return new ListWebSocketMessagesResponse
        {
            SessionId = sessionId,
            TotalMessages = total,
            Messages = summaries
        };
    }

    private sealed class WebSocketChunkSnapshot
    {
        public WebSocketChunkSnapshot(
            int sessionId,
            int messageId,
            WebSocketMessageSummary summary,
            int count,
            long totalBytes,
            byte[] chunk)
        {
            SessionId = sessionId;
            MessageId = messageId;
            Summary = summary;
            Count = count;
            TotalBytes = totalBytes;
            Chunk = chunk;
        }

        public int SessionId { get; }
        public int MessageId { get; }
        public WebSocketMessageSummary Summary { get; }
        public int Count { get; }
        public long TotalBytes { get; }
        public byte[] Chunk { get; }
    }

    private static List<WebSocketMessage> GetWebSocketMessages(Session session)
    {
        var webSocket = session.__oTunnel as WebSocket;
        return webSocket?.listMessages
            ?? throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.NotFound, ResourceText.English("BridgeErrors.BridgeDispatcher.GetWebSocket.SessionHasNoWebSocketMessages", session.id)), "BridgeErrors.BridgeDispatcher.GetWebSocket.SessionHasNoWebSocketMessages", session.id);
    }

    private static WebSocketMessageSummary ToWebSocketSummary(WebSocketMessage message)
    {
        var timestamp = message.IsOutbound ? message.Timers.dtBeginSend : message.Timers.dtDoneRead;
        return new WebSocketMessageSummary
        {
            MessageId = message.ID,
            Direction = message.IsOutbound ? WebSocketDirections.Sent : WebSocketDirections.Received,
            Opcode = message.FrameType.ToString().ToLowerInvariant(),
            IsFinal = message.IsFinalFrame,
            IsContinuation = message.FrameType == WebSocketFrameTypes.Continuation,
            WasAborted = message.WasAborted,
            CloseReason = message.FrameType == WebSocketFrameTypes.Close ? message.iCloseReason : (int?)null,
            PayloadLength = message.PayloadLength,
            TimestampUtc = timestamp.Year > 1900
                ? timestamp.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)
                : null
        };
    }
}
