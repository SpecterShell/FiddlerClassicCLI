// Verifies that the stdio MCP transport keeps protocol output isolated on stdout.
using System.Diagnostics;
using System.Text.Json;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class StdioTransportTests
{
    /// <summary>
    /// Verifies initialization, tool discovery, and a tool call produce only JSON-RPC messages on stdout.
    /// </summary>
    [Fact]
    public async Task WritesOnlyJsonRpcMessagesToStdout()
    {
        var executable = HostExecutable.Resolve();
        var startInfo = new ProcessStartInfo(executable, "--locale=en-US mcp stdio")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start the stdio MCP host.");

        try
        {
            await process.StandardInput.WriteLineAsync("""
                {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"tests","version":"1.0"}}}
                """);
            await process.StandardInput.FlushAsync(TestContext.Current.CancellationToken);
            var initializeLine = await ReadLine(process, TestContext.Current.CancellationToken);
            using var initialize = JsonDocument.Parse(initializeLine);
            Assert.Equal(1, initialize.RootElement.GetProperty("id").GetInt32());

            await process.StandardInput.WriteLineAsync("""
                {"jsonrpc":"2.0","method":"notifications/initialized"}
                """);
            await process.StandardInput.WriteLineAsync("""
                {"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}
                """);
            await process.StandardInput.FlushAsync(TestContext.Current.CancellationToken);
            var toolsLine = await ReadLine(process, TestContext.Current.CancellationToken);
            using var tools = JsonDocument.Parse(toolsLine);

            Assert.Equal(2, tools.RootElement.GetProperty("id").GetInt32());
            Assert.Equal(36, tools.RootElement.GetProperty("result").GetProperty("tools").GetArrayLength());
            Assert.Contains(tools.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray(),
                tool => tool.GetProperty("name").GetString() == "summarize_network_requests");

            var pipeTask = FakePipeServer.ServeOnceAsync(request => FakePipeServer.Success(
                request,
                new ListSessionsResponse
                {
                    TotalMatched = 1,
                    Sessions = new List<SessionSummary> { new() { Id = 23, Method = "GET", Url = "https://example.test/" } }
                }));
            await process.StandardInput.WriteLineAsync("""
                {"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"list_network_requests","arguments":{"pageSize":1}}}
                """);
            await process.StandardInput.FlushAsync(TestContext.Current.CancellationToken);
            var callLine = await ReadLine(process, TestContext.Current.CancellationToken);
            var bridgeRequest = await pipeTask;
            using var call = JsonDocument.Parse(callLine);

            Assert.Equal(Operations.ListSessions, bridgeRequest.Operation);
            Assert.Equal(3, call.RootElement.GetProperty("id").GetInt32());
            Assert.Contains("example.test", callLine);
            var structured = call.RootElement.GetProperty("result").GetProperty("structuredContent");
            Assert.Equal(23, structured.GetProperty("requests")[0].GetProperty("requestId").GetInt32());
            Assert.False(structured.TryGetProperty("sessions", out _));
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(TestContext.Current.CancellationToken);
            }
        }
    }

    [Fact]
    public async Task StdioSerializesValidationErrorsAndDoesNotLeakArgumentsOrResultsToStderr()
    {
        const string secretArg = "SYNTHETIC_STDIO_ARG_SECRET_99";
        const string secretResult = "SYNTHETIC_STDIO_RESULT_SECRET_88";
        var executable = HostExecutable.Resolve();
        var startInfo = new ProcessStartInfo(executable, "--locale=en-US mcp stdio")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.Environment["Logging__LogLevel__Default"] = "Trace";
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start the stdio MCP host.");

        try
        {
            await process.StandardInput.WriteLineAsync("""
                {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"tests","version":"1.0"}}}
                """);
            await process.StandardInput.FlushAsync(TestContext.Current.CancellationToken);
            _ = await ReadLine(process, TestContext.Current.CancellationToken);

            await process.StandardInput.WriteLineAsync("""
                {"jsonrpc":"2.0","method":"notifications/initialized"}
                """);

            // Invalid wait timeout must return a serialized MCP tool error without touching the bridge pipe.
            await process.StandardInput.WriteLineAsync("""
                {"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"replay_network_request","arguments":{"requestId":5,"wait":true,"timeoutMs":0}}}
                """);
            await process.StandardInput.FlushAsync(TestContext.Current.CancellationToken);
            var errorLine = await ReadLine(process, TestContext.Current.CancellationToken);
            using var errorDoc = JsonDocument.Parse(errorLine);
            Assert.Equal(2, errorDoc.RootElement.GetProperty("id").GetInt32());
            var errorResult = errorDoc.RootElement.GetProperty("result");
            Assert.True(errorResult.GetProperty("isError").GetBoolean());
            var errorText = errorResult.GetProperty("content")[0].GetProperty("text").GetString()!;
            using var errorPayload = JsonDocument.Parse(errorText);
            Assert.Equal(ErrorCodes.InvalidRequest, errorPayload.RootElement.GetProperty("error").GetProperty("code").GetString());
            Assert.Contains("timeoutMs must be between 1 and 60000", errorPayload.RootElement.GetProperty("error").GetProperty("message").GetString(), StringComparison.Ordinal);

            // Bridge errors must preserve stable error codes and safe messages over stdio.
            var conflictPipeTask = FakePipeServer.ServeOnceAsync(request => new BridgeResponse
            {
                ProtocolVersion = ProtocolConstants.Version,
                RequestId = request.RequestId,
                Success = false,
                Error = new BridgeError
                {
                    Code = ErrorCodes.NotFound,
                    Message = "Session 999 was not found."
                }
            });
            await process.StandardInput.WriteLineAsync("""
                {"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"get_network_request","arguments":{"requestId":999}}}
                """);
            await process.StandardInput.FlushAsync(TestContext.Current.CancellationToken);
            var bridgeErrorLine = await ReadLine(process, TestContext.Current.CancellationToken);
            _ = await conflictPipeTask;
            using var bridgeErrorDoc = JsonDocument.Parse(bridgeErrorLine);
            var bridgeErrorResult = bridgeErrorDoc.RootElement.GetProperty("result");
            Assert.True(bridgeErrorResult.GetProperty("isError").GetBoolean());
            using var bridgeErrorPayload = JsonDocument.Parse(bridgeErrorResult.GetProperty("content")[0].GetProperty("text").GetString()!);
            Assert.Equal(ErrorCodes.NotFound, bridgeErrorPayload.RootElement.GetProperty("error").GetProperty("code").GetString());
            Assert.Contains("Session 999 was not found.", bridgeErrorPayload.RootElement.GetProperty("error").GetProperty("message").GetString(), StringComparison.Ordinal);

            // Call with synthetic secret markers in arguments and response; stderr must never log them.
            var pipeTask = FakePipeServer.ServeOnceAsync(request => FakePipeServer.Success(
                request,
                new ListSessionsResponse
                {
                    TotalMatched = 1,
                    Sessions = new List<SessionSummary> { new() { Id = 41, Method = "GET", Url = $"https://example.test/{secretResult}" } }
                }));
            await process.StandardInput.WriteLineAsync(
                $"{{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{{\"name\":\"list_network_requests\",\"arguments\":{{\"urlContains\":\"{secretArg}\",\"pageSize\":1}}}}}}");
            await process.StandardInput.FlushAsync(TestContext.Current.CancellationToken);
            var okLine = await ReadLine(process, TestContext.Current.CancellationToken);
            _ = await pipeTask;
            using var okDoc = JsonDocument.Parse(okLine);
            Assert.Equal(3, okDoc.RootElement.GetProperty("id").GetInt32());

            process.StandardInput.Close();
            var stderr = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            await process.WaitForExitAsync(TestContext.Current.CancellationToken);
            Assert.DoesNotContain(secretArg, stderr, StringComparison.Ordinal);
            Assert.DoesNotContain(secretResult, stderr, StringComparison.Ordinal);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(TestContext.Current.CancellationToken);
            }
        }
    }

    /// <summary>
    /// Reads one protocol line and includes stderr diagnostics when the host exits early.
    /// </summary>
    /// <param name="process">The running stdio MCP host process.</param>
    /// <param name="cancellationToken">Cancels the stdout or stderr read.</param>
    private static async Task<string> ReadLine(Process process, CancellationToken cancellationToken)
    {
        var line = await process.StandardOutput.ReadLineAsync(cancellationToken);
        if (line is null)
        {
            var error = await process.StandardError.ReadToEndAsync(cancellationToken);
            throw new InvalidOperationException($"The stdio MCP host exited without a response. {error}");
        }

        return line;
    }
}
