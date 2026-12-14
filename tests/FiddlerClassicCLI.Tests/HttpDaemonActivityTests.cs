// Ensures HTTP admission counts only accepted requests and releases leases on failures.
using System.Net;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Protocol;
using Microsoft.AspNetCore.Http;

namespace FiddlerClassicCLI.Tests;

public sealed class HttpDaemonActivityTests
{
    [Theory]
    [InlineData("/mcp", true, false)]
    [InlineData("/mcp", false, true)]
    [InlineData("/other", false, false)]
    public async Task RejectedOrUnrelatedRequestsDoNotResetIdleTime(string path, bool origin, bool missingCredential)
    {
        var clock = new DaemonTestClock();
        var activity = new DaemonActivity(clock);
        activity.Configure(new DaemonShutdownSettings { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 });
        clock.Advance(TimeSpan.FromMinutes(1));
        var context = new DefaultHttpContext();
        context.Connection.Id = "test-connection";
        context.Request.Path = path;
        if (origin) context.Request.Headers.Origin = "https://untrusted.example";
        if (!missingCredential) context.Request.Headers.Authorization = "Bearer test-token";
        await HttpAccessPolicy.InvokeAsync(context, _ => Task.CompletedTask, HttpAuthenticationModes.Required,
            new SingleTokenCredentialProvider("test-token"), new HttpConnectionRegistry(), () => activity.TryBegin());
        Assert.True(activity.TryStopIfIdle());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AcceptedRequestHoldsLeaseThroughDispatchAndReleasesItOnError(bool anonymous)
    {
        var clock = new DaemonTestClock();
        var activity = new DaemonActivity(clock);
        activity.Configure(new DaemonShutdownSettings { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 });
        var context = new DefaultHttpContext();
        context.Connection.Id = "test-connection";
        context.Request.Path = "/mcp";
        context.Connection.LocalIpAddress = context.Connection.RemoteIpAddress = IPAddress.Loopback;
        context.Connection.LocalPort = 8877;
        context.Request.Host = new HostString("127.0.0.1", 8877);
        context.Request.Headers.Authorization = "Bearer test-token";
        await Assert.ThrowsAsync<IOException>(() => HttpAccessPolicy.InvokeAsync(context, _ =>
        {
            clock.Advance(TimeSpan.FromMinutes(2));
            Assert.False(activity.TryStopIfIdle());
            throw new IOException("Test endpoint failure");
        }, anonymous ? HttpAuthenticationModes.NonLoopback : HttpAuthenticationModes.Required,
            new SingleTokenCredentialProvider("test-token"), new HttpConnectionRegistry(), () => activity.TryBegin()));
        Assert.False(activity.TryStopIfIdle());
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(activity.TryStopIfIdle());
        var dispatched = false;
        await HttpAccessPolicy.InvokeAsync(context, _ => { dispatched = true; return Task.CompletedTask; },
            HttpAuthenticationModes.Required, new SingleTokenCredentialProvider("test-token"),
            new HttpConnectionRegistry(), () => activity.TryBegin());
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
        Assert.False(dispatched);
    }
}
