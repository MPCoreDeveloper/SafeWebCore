using System.Net;
using SafeWebCore.RequestBlocking.Abstractions;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Default process-local <see cref="IIpBanStore"/>: counts suspicious requests per address in a sliding window
/// and bans an address for a fixed duration once the threshold is reached.
/// </summary>
/// <remarks>
/// <para>
/// State lives in this process only. Behind multiple instances, register your own store (Redis, a distributed
/// cache, your WAF) so a ban applies everywhere.
/// </para>
/// <para>
/// The store is bounded: it tracks at most <c>maxTrackedIpAddresses</c> addresses and prunes idle entries.
/// When the cap is reached and nothing can be pruned, new addresses are simply not tracked — the store fails
/// open instead of growing without limit.
/// </para>
/// </remarks>
public sealed class InMemoryIpBanStore : IIpBanStore
{
    private const int PruneInterval = 256;
    private static readonly TimeSpan IdleRetention = TimeSpan.FromHours(1);

    private readonly Dictionary<IPAddress, Entry> _entries = [];
    private readonly Lock _sync = new();
    private readonly TimeProvider _timeProvider;
    private readonly int _maxTrackedIpAddresses;
    private int _hitsSincePrune;

    /// <summary>
    /// Creates a store that uses <see cref="TimeProvider.System"/> and tracks up to 10,000 addresses.
    /// </summary>
    public InMemoryIpBanStore()
        : this(TimeProvider.System, 10_000)
    {
    }

    /// <summary>
    /// Creates a store that uses the supplied clock and tracks up to 10,000 addresses.
    /// </summary>
    /// <param name="timeProvider">The clock used for windows and ban expiry.</param>
    public InMemoryIpBanStore(TimeProvider timeProvider)
        : this(timeProvider, 10_000)
    {
    }

    /// <summary>
    /// Creates a store with an explicit clock and address cap.
    /// </summary>
    /// <param name="timeProvider">The clock used for windows and ban expiry.</param>
    /// <param name="maxTrackedIpAddresses">Maximum number of addresses kept in memory.</param>
    public InMemoryIpBanStore(TimeProvider timeProvider, int maxTrackedIpAddresses)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTrackedIpAddresses, 1);

        _timeProvider = timeProvider;
        _maxTrackedIpAddresses = maxTrackedIpAddresses;
    }

    /// <summary>Number of addresses currently tracked (diagnostics and tests).</summary>
    public int TrackedAddressCount
    {
        get
        {
            lock (_sync)
            {
                return _entries.Count;
            }
        }
    }

    /// <inheritdoc />
    public bool IsBanned(IPAddress ipAddress)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);

        lock (_sync)
        {
            if (!_entries.TryGetValue(IpRuleSet.Normalize(ipAddress), out var entry))
            {
                return false;
            }

            if (entry.BannedUntil > _timeProvider.GetUtcNow())
            {
                return true;
            }

            entry.BannedUntil = default;
            return false;
        }
    }

    /// <inheritdoc />
    public bool RecordSuspiciousHit(IPAddress ipAddress, int threshold, TimeSpan window, TimeSpan banDuration)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);
        ArgumentOutOfRangeException.ThrowIfLessThan(threshold, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(banDuration, TimeSpan.Zero);

        lock (_sync)
        {
            var now = _timeProvider.GetUtcNow();
            var key = IpRuleSet.Normalize(ipAddress);

            if (!_entries.TryGetValue(key, out var entry))
            {
                PruneIdleEntries(now);
                if (_entries.Count >= _maxTrackedIpAddresses)
                {
                    return false;
                }

                entry = new Entry();
                _entries[key] = entry;
            }

            if (entry.BannedUntil > now)
            {
                return false;
            }

            if (entry.WindowStart == default || now - entry.WindowStart > window)
            {
                entry.Hits = 0;
                entry.WindowStart = now;
            }

            entry.Hits++;
            entry.LastSeen = now;

            if (entry.Hits < threshold)
            {
                return false;
            }

            entry.BannedUntil = now.Add(banDuration);
            entry.Hits = 0;
            entry.WindowStart = default;
            return true;
        }
    }

    /// <inheritdoc />
    public void Ban(IPAddress ipAddress, TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);

        lock (_sync)
        {
            var now = _timeProvider.GetUtcNow();
            var key = IpRuleSet.Normalize(ipAddress);

            if (!_entries.TryGetValue(key, out var entry))
            {
                PruneIdleEntries(now);
                if (_entries.Count >= _maxTrackedIpAddresses)
                {
                    return;
                }

                entry = new Entry();
                _entries[key] = entry;
            }

            entry.BannedUntil = now.Add(duration);
            entry.LastSeen = now;
        }
    }

    /// <inheritdoc />
    public bool Unban(IPAddress ipAddress)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);

        lock (_sync)
        {
            var key = IpRuleSet.Normalize(ipAddress);
            if (!_entries.TryGetValue(key, out var entry))
            {
                return false;
            }

            var wasBanned = entry.BannedUntil > _timeProvider.GetUtcNow();
            _entries.Remove(key);
            return wasBanned;
        }
    }

    private void PruneIdleEntries(DateTimeOffset now)
    {
        if (++_hitsSincePrune < PruneInterval && _entries.Count < _maxTrackedIpAddresses)
        {
            return;
        }

        _hitsSincePrune = 0;

        List<IPAddress>? stale = null;
        foreach (var (address, entry) in _entries)
        {
            if (entry.BannedUntil <= now && now - entry.LastSeen > IdleRetention)
            {
                (stale ??= []).Add(address);
            }
        }

        if (stale is null)
        {
            return;
        }

        foreach (var address in stale)
        {
            _entries.Remove(address);
        }
    }

    private sealed class Entry
    {
        public int Hits { get; set; }

        public DateTimeOffset WindowStart { get; set; }

        public DateTimeOffset BannedUntil { get; set; }

        public DateTimeOffset LastSeen { get; set; }
    }
}
