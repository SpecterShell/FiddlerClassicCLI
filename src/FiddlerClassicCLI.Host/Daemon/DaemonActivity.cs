// Coordinates operation admission and idle shutdown under one lock using monotonic elapsed time.
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Daemon;

internal sealed class DaemonActivity
{
    private readonly object _sync = new();
    private readonly TimeProvider _clock;
    private long _lastActivity;
    private int _activeOperations;
    private int _leases;
    private bool _stopping;
    private DaemonShutdownSettings _settings = new();

    internal DaemonActivity(TimeProvider? clock = null)
    {
        _clock = clock ?? TimeProvider.System;
        _lastActivity = _clock.GetTimestamp();
    }

    /// <summary>Admits work atomically with the idle decision. Dispose the lease after the operation finishes.</summary>
    /// <param name="countsAsActivity">False for status/list polling that must not reset the idle clock.</param>
    /// <returns>A lease, or null once shutdown has committed. Callers must then reject new work.</returns>
    internal IDisposable? TryBegin(bool countsAsActivity = true)
    {
        lock (_sync)
        {
            if (_stopping) return null;
            _leases++;
            if (countsAsActivity)
            {
                _activeOperations++;
                _lastActivity = _clock.GetTimestamp();
            }
            return new Operation(this, countsAsActivity);
        }
    }

    internal void Configure(DaemonShutdownSettings settings)
    {
        lock (_sync)
        {
            _settings = new DaemonShutdownSettings { Mode = settings.Mode, IdleTimeoutMinutes = settings.IdleTimeoutMinutes };
            _lastActivity = _clock.GetTimestamp();
        }
    }

    internal bool TryStopIfIdle()
    {
        lock (_sync)
        {
            if (_stopping || _settings.Mode != DaemonShutdownModes.Idle || _leases != 0
                || _clock.GetElapsedTime(_lastActivity) < TimeSpan.FromMinutes(_settings.IdleTimeoutMinutes))
                return false;
            _stopping = true;
            return true;
        }
    }

    /// <summary>Commits explicit daemon shutdown so new HTTP or control work is rejected immediately.</summary>
    internal void BeginStopping()
    {
        lock (_sync)
        {
            _stopping = true;
        }
    }

    internal void PopulateStatus(DaemonStatus status)
    {
        lock (_sync)
        {
            status.Shutdown = new DaemonShutdownSettings { Mode = _settings.Mode, IdleTimeoutMinutes = _settings.IdleTimeoutMinutes };
            status.ActiveOperationCount = _activeOperations;
            status.IdleSeconds = _clock.GetElapsedTime(_lastActivity).TotalSeconds;
        }
    }

    private sealed class Operation(DaemonActivity owner, bool countsAsActivity) : IDisposable
    {
        private DaemonActivity? _owner = owner;

        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            if (owner is null) return;
            lock (owner._sync)
            {
                owner._leases--;
                if (countsAsActivity)
                {
                    owner._activeOperations--;
                    owner._lastActivity = owner._clock.GetTimestamp();
                }
            }
        }
    }
}
