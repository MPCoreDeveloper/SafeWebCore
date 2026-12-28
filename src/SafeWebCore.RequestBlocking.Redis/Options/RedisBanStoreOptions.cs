namespace SafeWebCore.RequestBlocking.Redis.Options;

/// <summary>
/// Configuration for <c>RedisIpBanStore</c>: the shared key space and the local cache that keeps the per-request
/// path off Redis.
/// </summary>
/// <remarks>
/// <para>
/// Every site in a cluster must use the **same** <see cref="KeyPrefix"/> (and the same Redis database) to share bans
/// and hit counters. That is what makes site B reject an address that site A banned.
/// </para>
/// <para>
/// <see cref="LocalCacheDuration"/> trades freshness for latency: a ban issued on site A becomes visible on site B
/// within that window. Set it to <see cref="TimeSpan.Zero"/> when every request must read Redis.
/// </para>
/// </remarks>
public sealed class RedisBanStoreOptions
{
    /// <summary>
    /// Configuration section path used by default when binding from
    /// <see cref="Microsoft.Extensions.Configuration.IConfiguration"/>.
    /// </summary>
    public const string DefaultSectionName = "SafeWebCore:RequestBlocking:Redis";

    /// <summary>
    /// Prefix of every key this store writes. Default: <c>safewebcore:blocking:</c>.
    /// Use the same prefix on every site (and in every region of your cluster) to share bans.
    /// </summary>
    public string KeyPrefix { get; set; } = "safewebcore:blocking:";

    /// <summary>
    /// How long a ban decision is cached in this process before Redis is asked again. Default: two seconds.
    /// <see cref="TimeSpan.Zero"/> disables the cache and reads Redis on every request.
    /// </summary>
    public TimeSpan LocalCacheDuration { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The Redis database index to use. <see langword="null"/> (default) uses the connection's default database.
    /// </summary>
    public int? Database { get; set; }

    /// <summary>
    /// Maximum number of addresses kept in the local decision cache. Default: 10,000. When the cap is reached,
    /// expired entries are pruned; if none can be pruned new decisions are simply not cached (fail open, no growth).
    /// </summary>
    public int MaxCachedAddresses { get; set; } = 10_000;

    /// <summary>
    /// What to do when Redis cannot be reached or times out. Default: <see langword="true"/> — the store fails open
    /// (an unreachable Redis never blocks legitimate traffic) and logs a throttled warning. Set it to
    /// <see langword="false"/> to let the Redis failure surface instead, which fails the request rather than letting
    /// an attacker through while the cache is down.
    /// </summary>
    public bool FailOpen { get; set; } = true;
}
