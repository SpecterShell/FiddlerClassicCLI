// Reads and writes bounded length-prefixed UTF-8 JSON frames.
using FiddlerClassicCLI.Localization;
using System.Text;

namespace FiddlerClassicCLI.Protocol;

public static class FrameCodec
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    /// <summary>
    /// Reads one length-prefixed JSON frame, returning <see langword="null"/> for a clean EOF before a frame begins.
    /// </summary>
    /// <param name="stream">The stream containing the little-endian length prefix and UTF-8 payload.</param>
    /// <param name="cancellationToken">Cancels pending stream reads.</param>
    public static async Task<string?> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var lengthBuffer = new byte[sizeof(int)];
        var lengthRead = await ReadExactlyAsync(stream, lengthBuffer, allowCleanEof: true, cancellationToken)
            .ConfigureAwait(false);

        if (lengthRead == 0)
        {
            return null;
        }

        var length = lengthBuffer[0]
            | (lengthBuffer[1] << 8)
            | (lengthBuffer[2] << 16)
            | (lengthBuffer[3] << 24);
        if (length <= 0 || length > ProtocolConstants.MaxFrameBytes)
        {
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("Validation.FrameCodec.ReadAsync.FrameLengthIsOutsideTheAllowed", length)), "Validation.FrameCodec.ReadAsync.FrameLengthIsOutsideTheAllowed", length);
        }

        var payload = new byte[length];
        await ReadExactlyAsync(stream, payload, allowCleanEof: false, cancellationToken).ConfigureAwait(false);
        try
        {
            return StrictUtf8.GetString(payload);
        }
        catch (DecoderFallbackException exception)
        {
            throw ResourceErrors.Attach(
                new InvalidDataException(
                    ResourceText.English("Validation.FrameCodec.ReadAsync.FrameContainsInvalidUtf8"),
                    exception),
                "Validation.FrameCodec.ReadAsync.FrameContainsInvalidUtf8");
        }
    }

    /// <summary>
    /// Writes one bounded UTF-8 JSON frame and flushes it to the destination stream.
    /// </summary>
    /// <param name="stream">The stream that receives the framed payload.</param>
    /// <param name="json">The non-empty JSON document to frame.</param>
    /// <param name="cancellationToken">Cancels pending writes or the final flush.</param>
    public static async Task WriteAsync(Stream stream, string json, CancellationToken cancellationToken)
    {
        if (stream == null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (json == null)
        {
            throw new ArgumentNullException(nameof(json));
        }

        int byteCount;
        try
        {
            byteCount = StrictUtf8.GetByteCount(json);
        }
        catch (EncoderFallbackException exception)
        {
            throw ResourceErrors.Attach(
                new InvalidDataException(
                    ResourceText.English("Validation.FrameCodec.WriteAsync.FrameContainsInvalidUtf8"),
                    exception),
                "Validation.FrameCodec.WriteAsync.FrameContainsInvalidUtf8");
        }

        if (byteCount == 0 || byteCount > ProtocolConstants.MaxFrameBytes)
        {
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("Validation.FrameCodec.WriteAsync.FrameLengthIsOutsideTheAllowed", byteCount)), "Validation.FrameCodec.WriteAsync.FrameLengthIsOutsideTheAllowed", byteCount);
        }

        // Validate size before allocating, then emit the 4-byte little-endian length and UTF-8 body in one write.
        var frame = new byte[sizeof(int) + byteCount];
        frame[0] = (byte)byteCount;
        frame[1] = (byte)(byteCount >> 8);
        frame[2] = (byte)(byteCount >> 16);
        frame[3] = (byte)(byteCount >> 24);
        try
        {
            StrictUtf8.GetBytes(json, 0, json.Length, frame, sizeof(int));
        }
        catch (EncoderFallbackException exception)
        {
            throw ResourceErrors.Attach(
                new InvalidDataException(
                    ResourceText.English("Validation.FrameCodec.WriteAsync.FrameContainsInvalidUtf8"),
                    exception),
                "Validation.FrameCodec.WriteAsync.FrameContainsInvalidUtf8");
        }
        await stream.WriteAsync(frame, 0, frame.Length, cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Fills a buffer and distinguishes a clean pre-frame EOF from a truncated frame.
    /// </summary>
    /// <param name="stream">The source stream.</param>
    /// <param name="buffer">The buffer that must be filled.</param>
    /// <param name="allowCleanEof">Whether zero bytes at the initial read should return normally.</param>
    /// <param name="cancellationToken">Cancels pending stream reads.</param>
    private static async Task<int> ReadExactlyAsync(
        Stream stream,
        byte[] buffer,
        bool allowCleanEof,
        CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer, offset, buffer.Length - offset, cancellationToken)
                .ConfigureAwait(false);

            if (read == 0)
            {
                if (allowCleanEof && offset == 0)
                {
                    return 0;
                }

                throw ResourceErrors.Attach(new EndOfStreamException(ResourceText.English("Validation.FrameCodec.ReadExactlyAsync.TheStreamEndedBeforeTheFrame")), "Validation.FrameCodec.ReadExactlyAsync.TheStreamEndedBeforeTheFrame");
            }

            offset += read;
        }

        return offset;
    }
}
