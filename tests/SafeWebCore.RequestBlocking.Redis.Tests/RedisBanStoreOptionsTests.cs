using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Extensions;
using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Redis.Extensions;
using SafeWebCore.RequestBlocking.Redis.Infrastructure;
using SafeWebCore.RequestBlocking.Redis.Options;
using StackExchange.Redis;

namespace SafeWebCore.RequestBlocking.Redis.Tests;

/// <summary>
/// Defaults, startup validation and DI wiring of the Redis ban store.
/// </summary>
public sealed class RedisBanStoreOptionsTests
{
    [Fact]
    public void DefaultsShareOneKeySpaceWithAShortCache()
    {
        var options = new RedisBanStoreOptions();

        Assert.Equal("safewebcore:blocking:", options.KeyPrefix);
        Assert.Equal(TimeSpan.FromSeconds(2), options.LocalCacheDuration);
        Assert.Null(options.Database);
        Assert.Equal(10_000, options.MaxCachedAddresses);
        Assert.True(options.FailOpen);
    }

    [Fact]
    public void DefaultSectionNameIsDocumented()
        => Assert.Equal("SafeWebCore:RequestBlocking:Redis", RedisBanStoreOptions.DefaultSectionName);

    [Fact]
    public void DefaultOptionsAreValid()
        => Assert.True(new RedisBanStoreOptionsValidator().Validate(null, new RedisBanStoreOptions()).Succeeded);

    [Theory]
    [InlineData("", 20)]
    [InlineData("   ", 20)]
    public void AnEmptyPrefixFails(string prefix, int cacheSeconds)
    {
        var options = new RedisBanStoreOptions { KeyPrefix = prefix, LocalCacheDuration = TimeSpan.FromSeconds(cacheSeconds) };

        var result = new RedisBanStoreOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("KeyPrefix"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(301)]
    public void ACacheWindowOutsideTheRangeFails(int cacheSeconds)
    {
        var options = new RedisBanStoreOptions { LocalCacheDuration = TimeSpan.FromSeconds(cacheSeconds) };

        var result = new RedisBanStoreOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("LocalCacheDuration"));
    }

    [Fact]
    public void ANegativeDatabaseOrCacheSizeFails()
    {
        var options = new RedisBanStoreOptions { Database = -1, MaxCachedAddresses = 0 };

        var result = new RedisBanStoreOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("Database"));
        Assert.Contains(result.Failures, failure => failure.Contains("MaxCachedAddresses"));
    }

    [Fact]
    public void NullOptionsAreRejected()
        => Assert.Throws<ArgumentNullException>(() => new RedisBanStoreOptionsValidator().Validate(null, null!));

    [Fact]
    public void TheRedisStoreReplacesTheInMemoryStoreWhicheverOrderIsUsed()
    {
        var services = new ServiceCollection();
        services.AddSafeWebCoreRequestBlocking();
        services.AddSafeWebCoreRequestBlockingRedisStore();

        var descriptors = services.Where(d => d.ServiceType == typeof(IIpBanStore)).ToArray();

        Assert.Single(descriptors);
        Assert.Equal(typeof(RedisIpBanStore), descriptors[0].ImplementationType);
        Assert.DoesNotContain(descriptors, d => d.ImplementationType == typeof(InMemoryIpBanStore));
    }

    [Fact]
    public void AConnectionStringRegistersTheMultiplexer()
    {
        var services = new ServiceCollection();
        services.AddSafeWebCoreRequestBlockingRedisStore("localhost:6379");

        Assert.Contains(services, d => d.ServiceType == typeof(IConnectionMultiplexer));
        Assert.Contains(services, d => d.ServiceType == typeof(IIpBanStore) && d.ImplementationType == typeof(RedisIpBanStore));
    }

    [Fact]
    public void ConfigureOverloadAppliesTheOptions()
    {
        using var provider = new ServiceCollection()
            .AddSafeWebCoreRequestBlockingRedisStore(o => o.KeyPrefix = "site-a:")
            .BuildServiceProvider();

        Assert.Equal("site-a:", provider.GetRequiredService<IOptions<RedisBanStoreOptions>>().Value.KeyPrefix);
    }

    [Fact]
    public void ConfigurationOverloadBindsTheDefaultSection()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SafeWebCore:RequestBlocking:Redis:KeyPrefix"] = "shared:",
                ["SafeWebCore:RequestBlocking:Redis:LocalCacheDuration"] = "00:00:00",
                ["SafeWebCore:RequestBlocking:Redis:Database"] = "3"
            })
            .Build();

        using var provider = new ServiceCollection()
            .AddSafeWebCoreRequestBlockingRedisStore(configuration)
            .BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<RedisBanStoreOptions>>().Value;

        Assert.Equal("shared:", options.KeyPrefix);
        Assert.Equal(TimeSpan.Zero, options.LocalCacheDuration);
        Assert.Equal(3, options.Database);
    }

    [Fact]
    public void RegistrationOverloadsAreGuarded()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => RedisBanStoreServiceCollectionExtensions.AddSafeWebCoreRequestBlockingRedisStore(null!));
        Assert.Throws<ArgumentNullException>(() => services.AddSafeWebCoreRequestBlockingRedisStore((Action<RedisBanStoreOptions>)null!));
        Assert.Throws<ArgumentException>(() => services.AddSafeWebCoreRequestBlockingRedisStore(" "));
        Assert.Throws<ArgumentNullException>(() => services.AddSafeWebCoreRequestBlockingRedisStore((IConfiguration)null!));
        Assert.Throws<ArgumentException>(() => services.AddSafeWebCoreRequestBlockingRedisStore(new ConfigurationBuilder().Build(), " "));
    }
}
