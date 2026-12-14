// Verifies monotonic idle accounting and atomic admission without waiting for real idle minutes.
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class DaemonActivityTests
{
    [Fact]
    public void NeverIsDefaultAndPolicyChangesRestartTheIdleClock()
    {
        var clock = new DaemonTestClock();
        var activity = new DaemonActivity(clock);
        clock.Advance(TimeSpan.FromDays(100));
        Assert.False(activity.TryStopIfIdle());
        activity.Configure(new DaemonShutdownSettings { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 });
        Assert.False(activity.TryStopIfIdle());
        clock.Advance(TimeSpan.FromSeconds(59));
        Assert.False(activity.TryStopIfIdle());
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(activity.TryStopIfIdle());
        Assert.Null(activity.TryBegin());
        Assert.False(activity.TryStopIfIdle());
    }

    [Fact]
    public void ActiveWorkPreventsShutdownAndIdleStartsAfterCompletion()
    {
        var clock = new DaemonTestClock();
        var activity = new DaemonActivity(clock);
        activity.Configure(new DaemonShutdownSettings { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 });
        var operation = activity.TryBegin();
        clock.Advance(TimeSpan.FromHours(1));
        Assert.False(activity.TryStopIfIdle());
        var status = new DaemonStatus();
        activity.PopulateStatus(status);
        Assert.Equal(1, status.ActiveOperationCount);
        operation!.Dispose();
        operation.Dispose();
        Assert.False(activity.TryStopIfIdle());
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(activity.TryStopIfIdle());
    }

    [Fact]
    public void PollingProtectsItsExchangeWithoutResettingIdleOrReportingWork()
    {
        var clock = new DaemonTestClock();
        var activity = new DaemonActivity(clock);
        activity.Configure(new DaemonShutdownSettings { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 });
        using (activity.TryBegin(countsAsActivity: false))
        {
            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.False(activity.TryStopIfIdle());
            var status = new DaemonStatus();
            activity.PopulateStatus(status);
            Assert.Equal(0, status.ActiveOperationCount);
            Assert.Equal(60, status.IdleSeconds);
        }
        Assert.True(activity.TryStopIfIdle());
    }

    [Fact]
    public void ConcurrentAdmissionAndShutdownCannotBothWin()
    {
        for (var index = 0; index < 100; index++)
        {
            var clock = new DaemonTestClock();
            var activity = new DaemonActivity(clock);
            activity.Configure(new DaemonShutdownSettings { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 });
            clock.Advance(TimeSpan.FromMinutes(1));
            IDisposable? lease = null;
            var stopped = false;
            Parallel.Invoke(() => lease = activity.TryBegin(), () => stopped = activity.TryStopIfIdle());
            Assert.Equal(stopped, lease is null);
            lease?.Dispose();
        }
    }
}

internal sealed class DaemonTestClock : TimeProvider
{
    private long _ticks;
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => Interlocked.Read(ref _ticks);
    internal void Advance(TimeSpan duration) => Interlocked.Add(ref _ticks, duration.Ticks);
}
