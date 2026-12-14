// Validates streamed body and WebSocket chunk metadata before decoding or writing evidence bytes.
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Bridge;

internal static class ChunkValidation
{
    /// <summary>
    /// Verifies that a body chunk matches the requested session, direction, offset, and declared byte count.
    /// </summary>
    /// <param name="chunk">The bridge response chunk to validate.</param>
    /// <param name="expectedSessionId">The requested Fiddler session ID.</param>
    /// <param name="expectedDirection">The requested request or response direction.</param>
    /// <param name="expectedOffset">The requested starting byte offset.</param>
    /// <param name="maxLength">The maximum byte count requested for this chunk.</param>
    /// <param name="emptyResourceKey">The localization key used when a non-final chunk is empty.</param>
    /// <param name="expectedTotalBytes">Optional total byte count established by the first chunk to detect mid-stream mutations.</param>
    /// <returns>The exact decoded chunk bytes.</returns>
    public static byte[] ValidateBodyChunk(
        SessionBodyChunk chunk,
        int expectedSessionId,
        string expectedDirection,
        long expectedOffset,
        int maxLength,
        string emptyResourceKey,
        long? expectedTotalBytes = null)
    {
        if (chunk is null
            || expectedOffset < 0
            || maxLength < 1
            || chunk.SessionId != expectedSessionId
            || !string.Equals(chunk.Direction, expectedDirection, StringComparison.OrdinalIgnoreCase)
            || chunk.Offset != expectedOffset
            || chunk.BytesReturned < 0
            || chunk.BytesReturned > maxLength
            || chunk.TotalBytes < 0
            || (expectedTotalBytes.HasValue && chunk.TotalBytes != expectedTotalBytes.Value)
            || expectedOffset > chunk.TotalBytes
            || chunk.BytesReturned > chunk.TotalBytes - expectedOffset
            || chunk.Base64Data is null)
        {
            throw InvalidBodyChunk();
        }

        // EOF must agree with the chunk's own end position relative to its reported TotalBytes.
        var expectedEndOfBody = expectedOffset + chunk.BytesReturned == chunk.TotalBytes;
        if (chunk.EndOfBody != expectedEndOfBody)
        {
            throw InvalidBodyChunk();
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(chunk.Base64Data);
        }
        catch (FormatException exception)
        {
            throw InvalidBodyChunk(exception);
        }

        if (bytes.Length != chunk.BytesReturned)
        {
            throw InvalidBodyChunk();
        }

        if (!chunk.EndOfBody && bytes.Length == 0)
        {
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English(emptyResourceKey)), emptyResourceKey);
        }

        return bytes;
    }

    /// <summary>
    /// Verifies that a WebSocket chunk matches the requested session, message ID, offset, and declared byte count.
    /// </summary>
    /// <param name="chunk">The bridge response chunk to validate.</param>
    /// <param name="expectedSessionId">The requested Fiddler tunnel session ID.</param>
    /// <param name="expectedMessageId">The requested WebSocket message ID.</param>
    /// <param name="expectedOffset">The requested starting payload byte offset.</param>
    /// <param name="maxLength">The maximum byte count requested for this chunk.</param>
    /// <param name="emptyResourceKey">The localization key used when a non-final chunk is empty.</param>
    /// <param name="expectedTotalBytes">Optional total byte count established by the first chunk to detect mid-stream mutations.</param>
    /// <returns>The exact decoded payload bytes.</returns>
    public static byte[] ValidateWebSocketChunk(
        WebSocketMessageChunk chunk,
        int expectedSessionId,
        int expectedMessageId,
        long expectedOffset,
        int maxLength,
        string emptyResourceKey,
        long? expectedTotalBytes = null)
    {
        if (chunk is null
            || expectedOffset < 0
            || maxLength < 1
            || chunk.SessionId != expectedSessionId
            || chunk.MessageId != expectedMessageId
            || chunk.Offset != expectedOffset
            || chunk.BytesReturned < 0
            || chunk.BytesReturned > maxLength
            || chunk.TotalBytes < 0
            || (expectedTotalBytes.HasValue && chunk.TotalBytes != expectedTotalBytes.Value)
            || expectedOffset > chunk.TotalBytes
            || chunk.BytesReturned > chunk.TotalBytes - expectedOffset
            || chunk.Base64Data is null)
        {
            throw InvalidWebSocketChunk();
        }

        var expectedEndOfMessage = expectedOffset + chunk.BytesReturned == chunk.TotalBytes;
        if (chunk.EndOfMessage != expectedEndOfMessage)
        {
            throw InvalidWebSocketChunk();
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(chunk.Base64Data);
        }
        catch (FormatException exception)
        {
            throw InvalidWebSocketChunk(exception);
        }

        if (bytes.Length != chunk.BytesReturned)
        {
            throw InvalidWebSocketChunk();
        }

        if (!chunk.EndOfMessage && bytes.Length == 0)
        {
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English(emptyResourceKey)), emptyResourceKey);
        }

        return bytes;
    }

    private static InvalidDataException InvalidBodyChunk(Exception? inner = null)
    {
        return ResourceErrors.Attach(
            new InvalidDataException(ResourceText.English("HostErrors.ChunkValidation.InvalidBodyChunk"), inner),
            "HostErrors.ChunkValidation.InvalidBodyChunk");
    }

    private static InvalidDataException InvalidWebSocketChunk(Exception? inner = null)
    {
        return ResourceErrors.Attach(
            new InvalidDataException(ResourceText.English("HostErrors.ChunkValidation.InvalidWebSocketChunk"), inner),
            "HostErrors.ChunkValidation.InvalidWebSocketChunk");
    }
}
