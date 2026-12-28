using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Redis.Options;
using StackExchange.Redis;

namespace SafeWebCore.RequestBlocking.Redis.Infrastructure;

/// <summary>
/// An <see cref="IIpBanStore"/> on Redis: bans and auto-ban counters live in one shared key space, so every instance
/// and every site in the cluster sees the same decision.
/// </summary>
/// <remarks>
/// <para>
/// <b>Cross-site detection.</b> When site A blocks an address (or its auto-ban threshold fires), the ban key is written
/// to Redis. Site B, sharing the same <see cref="RedisBanStoreOptions.KeyPrefix"/> and database, reads that key and
/// rejects the next request — the attacker never gets a second, unguarded site. The hit counter is shared too, so noise
/// against site A counts towards the threshold on site B.
/// </para>
/// <para>
/// <b>Latency.</b> A decision is cached in this process for <see cref="RedisBanStoreOptions.LocalCacheDuration"/>
/// (two seconds by default), so the per-request path does not call Redis every time. A ban on another site becomes
/// visible within that window; set the duration to zero when you need an immediate read.
/// </para>
/// </remarks>
public sealed partial class RedisIpBanStore : IIpBanStore
{
    private const int FailureLogIntervalSeconds = 30;

    private readonly IBanBackend _backend;
    private readonly string _prefix;
    private readonly TimeSpan _cacheDuration;
    private readonly int _maxCachedAddresses;
    private readonly bool _failOpen;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RedisIpBanStore>? _logger;
    private readonly ConcurrentDictionary<IPAddress, CacheEntry> _cache = new();
    private DateTimeOffset _lastFailureLoggedAt = DateTimeOffset.MinValue;

    /// <summary>
    /// Creates the store for a Redis connection.
    /// </summary>
    /// <param name="connection">The Redis connection; the consumer owns its lifetime.</param>
    /// <param name="options">The store options.</param>
    /// <param name="timeProvider">The clock used by the local cache and the failure throttle.</param>
    /// <param name="logger">Optional logger for the throttled failure warning.</param>
    public RedisIpBanStore(
        IConnectionMultiplexer connection,
        IOptions<RedisBanStoreOptions> options,
        TimeProvider timeProvider,
        ILogger<RedisIpBanStore>? logger = null)
        : this(CreateBackend(connection, options), options.Value, timeProvider, logger)
    {
    }

    /// <summary>
    /// Creates the store on a specific backend (used by the tests).
    /// </summary>
    /// <param name="backend">The Redis backend.</param>
    /// <param name="options">The store options.</param>
    /// <param name="timeProvider">The clock used by the local cache and the failure throttle.</param>
    /// <param name="logger">Optional logger for the throttled failure warning.</param>
    internal RedisIpBanStore(
        IBanBackend backend,
        RedisBanStoreOptions options,
        TimeProvider timeProvider,
        ILogger<RedisIpBanStore>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(backend);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _backend = backend;
        _prefix = string.IsNullOrWhiteSpace(options.KeyPrefix) ? "safewebcore:blocking:" : options.KeyPrefix;
        _cacheDuration = options.LocalCacheDuration;
        _maxCachedAddresses = options.MaxCachedAddresses;
        _failOpen = options.FailOpen;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsBanned(IPAddress ipAddress)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);

        var address = Normalize(ipAddress);
        if (TryGetCached(address, out var cached))
        {
            return cached;
        }

        bool banned;
        try
        {
            banned = _backend.Exists(BanKey(address));
        }
        catch (Exception exception) when (IsRedisFailure(exception))
        {
            return OnFailure("IsBanned", exception);
        }

        Remember(address, banned);
        return banned;
    }

    /// <inheritdoc />
    public bool RecordSuspiciousHit(IPAddress ipAddress, int threshold, TimeSpan window, TimeSpan banDuration)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);
        ArgumentOutOfRangeException.ThrowIfLessThan(threshold, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(banDuration, TimeSpan.Zero);

        var address = Normalize(ipAddress);

        try
        {
            var hits = _backend.Increment(HitKey(address), window);

            if (hits < threshold)
            {
                return false;
            }

            _backend.Set(BanKey(address), banDuration);
            _backend.Delete(HitKey(address));
        }
        catch (Exception exception) when (IsRedisFailure(exception))
        {
            return OnFailure("RecordSuspiciousHit", exception);
        }

        Remember(address, banned: true);
        return true;
    }

    /// <inheritdoc />
    public void Ban(IPAddress ipAddress, TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);

        var address = Normalize(ipAddress);

        try
        {
            _backend.Set(BanKey(address), duration);
        }
        catch (Exception exception) when (IsRedisFailure(exception))
        {
            _ = OnFailure("Ban", exception);
            return;
        }

        Remember(address, banned: true);
    }

    /// <inheritdoc />
    public bool Unban(IPAddress ipAddress)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);

        var address = Normalize(ipAddress);

        bool wasBanned;
        try
        {
            wasBanned = _backend.Exists(BanKey(address));
            _backend.Delete(BanKey(address), HitKey(address));
        }
        catch (Exception exception) when (IsRedisFailure(exception))
        {
            return OnFailure("Unban", exception);
        }

        Remember(address, banned: false);
        return wasBanned;
    }

    /// <summary>
    /// The ban key for an address (diagnostics and tests).
    /// </summary>
    /// <param name="ipAddress">The address.</param>
    /// <returns>The key used in Redis.</returns>
    internal string BanKey(IPAddress ipAddress) => _prefix + "ban:" + ipAddress.ToString();

    /// <summary>
    /// The hit-counter key for an address (diagnostics and tests).
    /// </summary>
    /// <param name="ipAddress">The address.</param>
    /// <returns>The key used in Redis.</returns>
    internal string HitKey(IPAddress ipAddress) => _prefix + "hits:" + ipAddress.ToString();

    private static bool IsRedisFailure(Exception exception)
        => exception is RedisException or TimeoutException or ObjectDisposedException;

    /// <summary>
    /// Applies the failure policy: fail open (log and continue) or let the failure surface.
    /// </summary>
    /// <param name="operation">The operation that failed.</param>
    /// <param name="exception">The Redis failure.</param>
    /// <returns>The fail-open answer (<see langword="false"/>).</returns>
    private bool OnFailure(string operation, Exception exception)
    {
        if (!_failOpen)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
        }

        LogFailure(operation, exception);
        return false;
    }

    private void LogFailure(string operation, Exception exception)
    {
        if (_logger is null || !_logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        var now = _timeProvider.GetUtcNow();
        if (now - _lastFailureLoggedAt < TimeSpan.FromSeconds(FailureLogIntervalSeconds))
        {
            return;
        }

        _lastFailureLoggedAt = now;
        LogStoreFailure(_logger, operation, exception.GetType().Name, exception.Message);
    }

    [LoggerMessage(
        EventId = 5001,
        Level = LogLevel.Warning,
        Message = "Redis ban store {Operation} failed ({ExceptionType}: {Message}); failing open until Redis recovers.")]
    private static partial void LogStoreFailure(ILogger logger, string operation, string exceptionType, string message);

    private static StackExchangeRedisBanBackend CreateBackend(IConnectionMultiplexer connection, IOptions<RedisBanStoreOptions> options)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(options);

        return new StackExchangeRedisBanBackend(connection.GetDatabase(options.Value.Database ?? -1));
    }

    private static IPAddress Normalize(IPAddress address)
        => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    private bool TryGetCached(IPAddress address, out bool banned)
    {
        banned = false;

        if (_cacheDuration <= TimeSpan.Zero)
        {
            return false;
        }

        if (_cache.TryGetValue(address, out var entry) && entry.ExpiresAt > _timeProvider.GetUtcNow())
        {
            banned = entry.Banned;
            return true;
        }

        return false;
    }

    private void Remember(IPAddress address, bool banned)
    {
        if (_cacheDuration <= TimeSpan.Zero)
        {
            return;
        }

        PruneExpiredEntries();

        if (_cache.Count >= _maxCachedAddresses && !_cache.ContainsKey(address))
        {
            return;
        }

        _cache[address] = new CacheEntry(banned, _timeProvider.GetUtcNow() + _cacheDuration);
    }

    private void PruneExpiredEntries()
    {
        if (_cache.Count < _maxCachedAddresses)
        {
            return;
        }

        var now = _timeProvider.GetUtcNow();
        foreach (var (address, entry) in _cache)
        {
            if (entry.ExpiresAt <= now)
            {
                _cache.TryRemove(address, out _);
            }
        }
    }

    private readonly record struct CacheEntry(bool Banned, DateTimeOffset ExpiresAt);
}
