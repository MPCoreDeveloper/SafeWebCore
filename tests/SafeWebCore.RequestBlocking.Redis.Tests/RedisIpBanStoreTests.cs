using System.Net;
using SafeWebCore.RequestBlocking.Redis.Infrastructure;

namespace SafeWebCore.RequestBlocking.Redis.Tests;

/// <summary>
/// The store's ban logic, including the scenario that matters in a cluster: site A bans, site B rejects.
/// </summary>
public sealed class RedisIpBanStoreTests
{
    private static readonly IPAddress Client = IPAddress.Parse(RedisStoreTestHost.ClientIp);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan BanDuration = TimeSpan.FromMinutes(30);

    [Fact]
    public void NewStoreReportsNothingBanned()
    {
        var (store, backend, _) = RedisStoreTestHost.Create();

        Assert.False(store.IsBanned(Client));
        Assert.Equal(1, backend.ExistsCalls);
    }

    [Fact]
    public void BanWritesTheSharedBanKey()
    {
        var (store, backend, _) = RedisStoreTestHost.Create();

        store.Ban(Client, BanDuration);

        var key = "safewebcore:blocking:ban:" + RedisStoreTestHost.ClientIp;
        Assert.True(store.IsBanned(Client));
        Assert.Contains(key, backend.Keys);
        Assert.NotNull(backend.Peek(key));
    }

    [Fact]
    public void FirstSiteBansAndTheSecondSiteRejectsImmediately()
    {
        var (siteA, backend, clock) = RedisStoreTestHost.Create();
        var siteB = RedisStoreTestHost.CreateSecondSite(backend, clock);

        Assert.False(siteB.IsBanned(Client));
        siteA.Ban(Client, BanDuration);

        Assert.True(siteB.IsBanned(Client));
    }

    [Fact]
    public void SecondSiteSeesTheBanAfterItsLocalCacheExpires()
    {
        var (siteA, backend, clock) = RedisStoreTestHost.Create();
        var siteB = RedisStoreTestHost.CreateSecondSite(backend, clock, TimeSpan.FromSeconds(2));

        Assert.False(siteB.IsBanned(Client));

        siteA.Ban(Client, BanDuration);
        Assert.False(siteB.IsBanned(Client));

        clock.Advance(TimeSpan.FromSeconds(3));

        Assert.True(siteB.IsBanned(Client));
    }

    [Fact]
    public void LocalCacheAvoidsRedisButUnbanInvalidatesIt()
    {
        var (store, backend, _) = RedisStoreTestHost.Create(cacheDuration: TimeSpan.FromSeconds(5));

        Assert.False(store.IsBanned(Client));
        Assert.False(store.IsBanned(Client));
        Assert.Equal(1, backend.ExistsCalls);

        store.Ban(Client, BanDuration);
        Assert.True(store.IsBanned(Client));
        Assert.Equal(1, backend.ExistsCalls);

        Assert.True(store.Unban(Client));
        Assert.False(store.IsBanned(Client));
    }

    [Fact]
    public void ThresholdBansOnceAndClearsTheCounter()
    {
        var (store, backend, _) = RedisStoreTestHost.Create();

        Assert.False(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
        Assert.True(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
        Assert.True(store.IsBanned(Client));
        Assert.DoesNotContain("safewebcore:blocking:hits:" + RedisStoreTestHost.ClientIp, backend.Keys);
    }

    [Fact]
    public void HitCounterIsSharedBetweenSites()
    {
        var (siteA, backend, clock) = RedisStoreTestHost.Create();
        var siteB = RedisStoreTestHost.CreateSecondSite(backend, clock);

        Assert.False(siteA.RecordSuspiciousHit(Client, 3, Window, BanDuration));
        Assert.False(siteB.RecordSuspiciousHit(Client, 3, Window, BanDuration));
        Assert.True(siteA.RecordSuspiciousHit(Client, 3, Window, BanDuration));

        Assert.True(siteB.IsBanned(Client));
    }

    [Fact]
    public void TheWindowStartsANewCount()
    {
        var (store, _, clock) = RedisStoreTestHost.Create();

        Assert.False(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));

        clock.Advance(Window + TimeSpan.FromSeconds(1));

        Assert.False(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
        Assert.True(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
    }

    [Fact]
    public void UnbanRemovesTheBanAndTheCounter()
    {
        var (store, backend, _) = RedisStoreTestHost.Create();
        store.Ban(Client, BanDuration);

        Assert.True(store.Unban(Client));
        Assert.False(store.IsBanned(Client));
        Assert.False(store.Unban(Client));
        Assert.Empty(backend.Keys);
    }

    [Fact]
    public void MappedIpv6AddressesUseTheIpv4Key()
    {
        var (store, backend, _) = RedisStoreTestHost.Create();

        store.Ban(IPAddress.Parse("::ffff:203.0.113.7"), BanDuration);

        Assert.Contains("safewebcore:blocking:ban:203.0.113.7", backend.Keys);
        Assert.True(store.IsBanned(Client));
    }

    [Fact]
    public void TheConfiguredPrefixIsUsedForEveryKey()
    {
        var (store, backend, _) = RedisStoreTestHost.Create(keyPrefix: "tenant-a:blocking:");

        store.Ban(Client, BanDuration);
        store.RecordSuspiciousHit(IPAddress.Parse("198.51.100.9"), 2, Window, BanDuration);

        Assert.All(backend.Keys, key => Assert.StartsWith("tenant-a:blocking:", key, StringComparison.Ordinal));
    }

    [Fact]
    public void TheCacheStaysBoundedAndKeepsAnsweringCorrectly()
    {
        var (store, _, _) = RedisStoreTestHost.Create(cacheDuration: TimeSpan.FromSeconds(5), maxCachedAddresses: 1);
        var other = IPAddress.Parse("198.51.100.9");

        store.Ban(Client, BanDuration);
        store.Ban(other, BanDuration);

        Assert.True(store.IsBanned(Client));
        Assert.True(store.IsBanned(other));
    }

    [Fact]
    public void ArgumentsAreGuarded()
    {
        var (store, _, _) = RedisStoreTestHost.Create();

        Assert.Throws<ArgumentNullException>(() => store.IsBanned(null!));
        Assert.Throws<ArgumentNullException>(() => store.RecordSuspiciousHit(null!, 1, Window, BanDuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.RecordSuspiciousHit(Client, 0, Window, BanDuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.RecordSuspiciousHit(Client, 1, TimeSpan.Zero, BanDuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.RecordSuspiciousHit(Client, 1, Window, TimeSpan.Zero));
        Assert.Throws<ArgumentNullException>(() => store.Ban(null!, BanDuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.Ban(Client, TimeSpan.Zero));
        Assert.Throws<ArgumentNullException>(() => store.Unban(null!));
    }

    [Fact]
    public void InternalConstructorIsGuarded()
    {
        var clock = new ManualTimeProvider();

        Assert.Throws<ArgumentNullException>(() => new RedisIpBanStore(null!, new Options.RedisBanStoreOptions(), clock));
        Assert.Throws<ArgumentNullException>(() => new RedisIpBanStore(new FakeBanBackend(clock), null!, clock));
        Assert.Throws<ArgumentNullException>(() => new RedisIpBanStore(new FakeBanBackend(clock), new Options.RedisBanStoreOptions(), null!));
    }

    [Fact]
    public void IncrementScriptIsAtomicAndExpiresTheCounter()
    {
        Assert.Contains("INCR", StackExchangeRedisBanBackend.IncrementScript, StringComparison.Ordinal);
        Assert.Contains("PEXPIRE", StackExchangeRedisBanBackend.IncrementScript, StringComparison.Ordinal);
        Assert.Contains("KEYS[1]", StackExchangeRedisBanBackend.IncrementScript, StringComparison.Ordinal);
        Assert.Contains("ARGV[1]", StackExchangeRedisBanBackend.IncrementScript, StringComparison.Ordinal);
    }

    [Fact]
    public void FailOpenKeepsServingWhenRedisIsDown()
    {
        var store = CreateFailingStore(new TimeoutException("redis down"));

        Assert.False(store.IsBanned(Client));
        Assert.False(store.RecordSuspiciousHit(Client, 1, Window, BanDuration));
        Assert.False(store.Unban(Client));

        var exception = Record.Exception(() => store.Ban(Client, BanDuration));
        Assert.Null(exception);
    }

    [Fact]
    public void FailClosedPropagatesTheRedisFailure()
    {
        var store = CreateFailingStore(new TimeoutException("redis down"), failOpen: false);

        Assert.Throws<TimeoutException>(() => store.IsBanned(Client));
        Assert.Throws<TimeoutException>(() => store.Ban(Client, BanDuration));
        Assert.Throws<TimeoutException>(() => store.RecordSuspiciousHit(Client, 1, Window, BanDuration));
        Assert.Throws<TimeoutException>(() => store.Unban(Client));
    }

    [Fact]
    public void UnexpectedExceptionsAreNeverSwallowed()
    {
        var store = CreateFailingStore(new InvalidOperationException("a bug, not a Redis outage"));

        Assert.Throws<InvalidOperationException>(() => store.IsBanned(Client));
    }

    private static RedisIpBanStore CreateFailingStore(Exception failure, bool failOpen = true)
        => new(
            new ThrowingBanBackend(failure),
            new Options.RedisBanStoreOptions { FailOpen = failOpen, LocalCacheDuration = TimeSpan.Zero },
            new ManualTimeProvider());
}
