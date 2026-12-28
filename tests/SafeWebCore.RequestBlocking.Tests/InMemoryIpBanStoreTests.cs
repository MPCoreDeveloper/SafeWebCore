using System.Net;
using SafeWebCore.RequestBlocking.Infrastructure;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// The default ban store: window counting, thresholds, expiry, capacity and input guards.
/// </summary>
public sealed class InMemoryIpBanStoreTests
{
    private static readonly IPAddress Client = IPAddress.Parse("203.0.113.7");
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan BanDuration = TimeSpan.FromMinutes(30);

    [Fact]
    public void NewStoreReportsNothingBanned()
    {
        var store = new InMemoryIpBanStore(new ManualTimeProvider());

        Assert.False(store.IsBanned(Client));
        Assert.Equal(0, store.TrackedAddressCount);
    }

    [Fact]
    public void ThresholdBansOnceAndOnlyOnce()
    {
        var timeProvider = new ManualTimeProvider();
        var store = new InMemoryIpBanStore(timeProvider);

        Assert.False(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
        Assert.True(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
        Assert.True(store.IsBanned(Client));
        Assert.False(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
    }

    [Fact]
    public void BanExpiresAfterItsDuration()
    {
        var timeProvider = new ManualTimeProvider();
        var store = new InMemoryIpBanStore(timeProvider);

        store.Ban(Client, BanDuration);
        Assert.True(store.IsBanned(Client));

        timeProvider.Advance(BanDuration + TimeSpan.FromSeconds(1));

        Assert.False(store.IsBanned(Client));
    }

    [Fact]
    public void WindowResetsTheHitCounter()
    {
        var timeProvider = new ManualTimeProvider();
        var store = new InMemoryIpBanStore(timeProvider);

        Assert.False(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));

        timeProvider.Advance(Window + TimeSpan.FromSeconds(1));

        Assert.False(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
        Assert.True(store.RecordSuspiciousHit(Client, 2, Window, BanDuration));
    }

    [Fact]
    public void ExplicitBanAndUnbanRoundTrip()
    {
        var store = new InMemoryIpBanStore(new ManualTimeProvider());

        store.Ban(Client, BanDuration);
        Assert.True(store.IsBanned(Client));
        Assert.True(store.Unban(Client));
        Assert.False(store.IsBanned(Client));
        Assert.False(store.Unban(Client));
    }

    [Fact]
    public void BansAreTrackedPerAddress()
    {
        var store = new InMemoryIpBanStore(new ManualTimeProvider());
        var other = IPAddress.Parse("198.51.100.9");

        store.Ban(Client, BanDuration);

        Assert.True(store.IsBanned(Client));
        Assert.False(store.IsBanned(other));
    }

    [Fact]
    public void MappedIpv6AddressSharesTheBanWithItsIpv4Form()
    {
        var store = new InMemoryIpBanStore(new ManualTimeProvider());

        store.Ban(IPAddress.Parse("::ffff:203.0.113.7"), BanDuration);

        Assert.True(store.IsBanned(Client));
    }

    [Fact]
    public void StoreFailsOpenWhenItsCapacityIsReached()
    {
        var store = new InMemoryIpBanStore(new ManualTimeProvider(), maxTrackedIpAddresses: 1);
        var other = IPAddress.Parse("198.51.100.9");

        store.Ban(Client, BanDuration);
        Assert.True(store.IsBanned(Client));
        Assert.Equal(1, store.TrackedAddressCount);

        Assert.False(store.RecordSuspiciousHit(other, 1, Window, BanDuration));
        Assert.False(store.IsBanned(other));
        Assert.Equal(1, store.TrackedAddressCount);
    }

    [Fact]
    public void ConstructorAndArgumentsAreGuarded()
    {
        var timeProvider = new ManualTimeProvider();

        Assert.Throws<ArgumentNullException>(() => new InMemoryIpBanStore(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new InMemoryIpBanStore(timeProvider, 0));

        var store = new InMemoryIpBanStore(timeProvider);

        Assert.Throws<ArgumentNullException>(() => store.IsBanned(null!));
        Assert.Throws<ArgumentNullException>(() => store.RecordSuspiciousHit(null!, 1, Window, BanDuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.RecordSuspiciousHit(Client, 0, Window, BanDuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.RecordSuspiciousHit(Client, 1, TimeSpan.Zero, BanDuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.RecordSuspiciousHit(Client, 1, Window, TimeSpan.Zero));
        Assert.Throws<ArgumentNullException>(() => store.Ban(null!, BanDuration));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.Ban(Client, TimeSpan.Zero));
        Assert.Throws<ArgumentNullException>(() => store.Unban(null!));
    }
}
