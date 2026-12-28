using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Redis.Infrastructure;
using SafeWebCore.RequestBlocking.Redis.Options;

namespace SafeWebCore.RequestBlocking.Redis.Tests;

/// <summary>
/// Deterministic clock so the local cache and the hit window can be tested without waiting.
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; private set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;

    public void Advance(TimeSpan delta) => UtcNow += delta;
}

internal sealed class StubOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    where T : class
{
    public T CurrentValue { get; } = value;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

/// <summary>
/// In-memory stand-in for Redis that behaves like the four commands the store uses (EXISTS, INCR+PEXPIRE, SET, DEL),
/// so the store's real logic is exercised without a Redis server.
/// </summary>
internal sealed class FakeBanBackend(ManualTimeProvider clock) : IBanBackend
{
    private readonly Dictionary<string, Entry> _keys = [];

    /// <summary>Number of EXISTS calls, to prove the local cache avoids Redis.</summary>
    public int ExistsCalls { get; private set; }

    /// <summary>The keys currently stored (diagnostics).</summary>
    public IReadOnlyCollection<string> Keys => _keys.Keys;

    /// <summary>The value and expiry of a key, or <see langword="null"/>.</summary>
    public (long Value, DateTimeOffset ExpiresAt)? Peek(string key)
        => _keys.TryGetValue(key, out var entry) ? (entry.Value, entry.ExpiresAt) : null;

    /// <inheritdoc />
    public bool Exists(string key)
    {
        ExistsCalls++;
        return Live(key) is not null;
    }

    /// <inheritdoc />
    public long Increment(string key, TimeSpan timeToLive)
    {
        var current = Live(key);
        var value = (current?.Value ?? 0) + 1;
        _keys[key] = new Entry(value, current?.ExpiresAt ?? clock.GetUtcNow() + timeToLive);
        return value;
    }

    /// <inheritdoc />
    public void Set(string key, TimeSpan timeToLive) => _keys[key] = new Entry(1, clock.GetUtcNow() + timeToLive);

    /// <inheritdoc />
    public void Delete(params string[] keys)
    {
        foreach (var key in keys)
        {
            _keys.Remove(key);
        }
    }

    private Entry? Live(string key)
        => _keys.TryGetValue(key, out var entry) && entry.ExpiresAt > clock.GetUtcNow() ? entry : null;

    private sealed record Entry(long Value, DateTimeOffset ExpiresAt);
}

/// <summary>
/// A backend that fails every call, to exercise the fail-open and fail-closed policies.
/// </summary>
internal sealed class ThrowingBanBackend(Exception failure) : IBanBackend
{
    /// <inheritdoc />
    public bool Exists(string key) => throw failure;

    /// <inheritdoc />
    public long Increment(string key, TimeSpan timeToLive) => throw failure;

    /// <inheritdoc />
    public void Set(string key, TimeSpan timeToLive) => throw failure;

    /// <inheritdoc />
    public void Delete(params string[] keys) => throw failure;
}

internal static class RedisStoreTestHost
{
    public const string ClientIp = "203.0.113.7";

    public static (RedisIpBanStore Store, FakeBanBackend Backend, ManualTimeProvider Clock) Create(
        string? keyPrefix = null,
        TimeSpan? cacheDuration = null,
        int maxCachedAddresses = 10_000)
    {
        var clock = new ManualTimeProvider();
        var backend = new FakeBanBackend(clock);
        var options = new RedisBanStoreOptions
        {
            LocalCacheDuration = cacheDuration ?? TimeSpan.Zero,
            MaxCachedAddresses = maxCachedAddresses
        };

        if (keyPrefix is not null)
        {
            options.KeyPrefix = keyPrefix;
        }

        return (new RedisIpBanStore(backend, options, clock), backend, clock);
    }

    /// <summary>
    /// A second store on the same backend: the second site in the cluster.
    /// </summary>
    public static RedisIpBanStore CreateSecondSite(FakeBanBackend backend, ManualTimeProvider clock, TimeSpan? cacheDuration = null)
        => new(
            backend,
            new RedisBanStoreOptions { LocalCacheDuration = cacheDuration ?? TimeSpan.Zero },
            clock);
}
