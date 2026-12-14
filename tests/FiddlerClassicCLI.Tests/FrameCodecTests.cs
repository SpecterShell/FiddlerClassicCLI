// Verifies frame round trips, limits, truncation handling, and clean EOF behavior.
using System.Text;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class FrameCodecTests
{
    /// <summary>
    /// Verifies framed JSON preserves non-ASCII UTF-8 content through a complete round trip.
    /// </summary>
    [Fact]
    public async Task RoundTripsUtf8Json()
    {
        const string payload = "{\"message\":\"hello \u4e16\u754c\"}";
        await using var stream = new MemoryStream();

        await FrameCodec.WriteAsync(stream, payload, CancellationToken.None);
        stream.Position = 0;

        Assert.Equal(payload, await FrameCodec.ReadAsync(stream, CancellationToken.None));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(ProtocolConstants.MaxFrameBytes + 1)]
    public async Task RejectsInvalidFrameLengths(int length)
    {
        var prefix = BitConverter.GetBytes(length);
        await using var stream = new MemoryStream(prefix);

        await Assert.ThrowsAsync<InvalidDataException>(() => FrameCodec.ReadAsync(stream, CancellationToken.None));
    }

    [Fact]
    public async Task RejectsTruncatedFrames()
    {
        await using var stream = new MemoryStream();
        await stream.WriteAsync(BitConverter.GetBytes(10), TestContext.Current.CancellationToken);
        await stream.WriteAsync(Encoding.UTF8.GetBytes("short"), TestContext.Current.CancellationToken);
        stream.Position = 0;

        await Assert.ThrowsAsync<EndOfStreamException>(() => FrameCodec.ReadAsync(stream, CancellationToken.None));
    }

    [Fact]
    public async Task CleanEofReturnsNull()
    {
        await using var stream = new MemoryStream();
        Assert.Null(await FrameCodec.ReadAsync(stream, CancellationToken.None));
    }

    [Fact]
    public async Task RejectsOversizedOutboundFrameBeforeWriting()
    {
        await using var stream = new MemoryStream();
        var oversized = new string('a', ProtocolConstants.MaxFrameBytes + 1);

        await Assert.ThrowsAsync<InvalidDataException>(() => FrameCodec.WriteAsync(stream, oversized, CancellationToken.None));
        Assert.Equal(0, stream.Length);
    }

    [Fact]
    public async Task RejectsInvalidUtf8InboundAndUnpairedSurrogateOutbound()
    {
        await using var invalidReadStream = new MemoryStream();
        var invalidUtf8 = new byte[] { 0x7B, 0x22, 0xFF, 0xFE, 0x22, 0x7D };
        await invalidReadStream.WriteAsync(BitConverter.GetBytes(invalidUtf8.Length), TestContext.Current.CancellationToken);
        await invalidReadStream.WriteAsync(invalidUtf8, TestContext.Current.CancellationToken);
        invalidReadStream.Position = 0;

        await Assert.ThrowsAsync<InvalidDataException>(() => FrameCodec.ReadAsync(invalidReadStream, CancellationToken.None));

        await using var invalidWriteStream = new MemoryStream();
        await Assert.ThrowsAsync<InvalidDataException>(() => FrameCodec.WriteAsync(invalidWriteStream, "{\"bad\":\"\uD800\"}", CancellationToken.None));
        Assert.Equal(0, invalidWriteStream.Length);
    }

    [Fact]
    public async Task RejectsPartialLengthPrefixAndReadsConsecutiveFrames()
    {
        await using var partialPrefix = new MemoryStream(new byte[] { 0x05, 0x00 });
        await Assert.ThrowsAsync<EndOfStreamException>(() => FrameCodec.ReadAsync(partialPrefix, CancellationToken.None));

        await using var multi = new MemoryStream();
        await FrameCodec.WriteAsync(multi, "{\"seq\":1}", CancellationToken.None);
        await FrameCodec.WriteAsync(multi, "{\"seq\":2}", CancellationToken.None);
        multi.Position = 0;

        Assert.Equal("{\"seq\":1}", await FrameCodec.ReadAsync(multi, CancellationToken.None));
        Assert.Equal("{\"seq\":2}", await FrameCodec.ReadAsync(multi, CancellationToken.None));
        Assert.Null(await FrameCodec.ReadAsync(multi, CancellationToken.None));
    }
}
