using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.RequestBlocking.Extensions;
using SafeWebCore.FraudDetection.RequestBlocking.Infrastructure;
using SafeWebCore.FraudDetection.RequestBlocking.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Infrastructure;

namespace SafeWebCore.FraudDetection.RequestBlocking.Tests;

/// <summary>
/// Defaults, startup validation and DI wiring of the fraud-to-ban bridge.
/// </summary>
public sealed class FraudBanBridgeOptionsTests
{
    [Fact]
    public void DefaultsBanOnBlockRequestAndOnScannersForOneHour()
    {
        var options = new FraudBanBridgeOptions();

        Assert.True(options.Enabled);
        Assert.Equal(TimeSpan.FromHours(1), options.BanDuration);
        Assert.True(options.BanOnBlockRequest);
        Assert.Null(options.MinimumRiskLevel);
        Assert.True(options.BanDetectedScanners);
        Assert.Equal(0, options.MinimumSuspicionScore);
        Assert.True(options.SkipAuthorizedPenTests);
    }

    [Fact]
    public void DefaultSectionNameIsDocumented()
        => Assert.Equal("SafeWebCore:FraudDetection:RequestBlocking", FraudBanBridgeOptions.DefaultSectionName);

    [Fact]
    public void DefaultOptionsAreValid()
        => Assert.True(new FraudBanBridgeOptionsValidator().Validate(null, new FraudBanBridgeOptions()).Succeeded);

    [Fact]
    public void DisabledBridgeSkipsTheOtherChecks()
    {
        var options = new FraudBanBridgeOptions
        {
            Enabled = false,
            BanDuration = TimeSpan.Zero,
            BanOnBlockRequest = false,
            BanDetectedScanners = false
        };

        Assert.True(new FraudBanBridgeOptionsValidator().Validate(null, options).Succeeded);
    }

    [Fact]
    public void NonPositiveBanDurationFails()
    {
        var result = new FraudBanBridgeOptionsValidator()
            .Validate(null, new FraudBanBridgeOptions { BanDuration = TimeSpan.Zero });

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("BanDuration"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void ScoreOutsideTheRangeFails(int score)
    {
        var result = new FraudBanBridgeOptionsValidator()
            .Validate(null, new FraudBanBridgeOptions { MinimumSuspicionScore = score });

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("MinimumSuspicionScore"));
    }

    [Fact]
    public void EveryTriggerOffFails()
    {
        var options = new FraudBanBridgeOptions
        {
            BanOnBlockRequest = false,
            BanDetectedScanners = false,
            MinimumRiskLevel = null,
            MinimumSuspicionScore = 0
        };

        var result = new FraudBanBridgeOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("every trigger is off"));
    }

    [Fact]
    public void NullOptionsAreRejected()
        => Assert.Throws<ArgumentNullException>(() => new FraudBanBridgeOptionsValidator().Validate(null, null!));

    [Fact]
    public void RegistrationWiresTheBanStoreAccessorAndSink()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddFraudBanBridge()
            .BuildServiceProvider();

        Assert.IsType<InMemoryIpBanStore>(provider.GetRequiredService<IIpBanStore>());
        Assert.NotNull(provider.GetRequiredService<IHttpContextAccessor>());
        Assert.Contains(provider.GetServices<IFraudEventSink>(), sink => sink is FraudBanEventSink);
        Assert.NotNull(provider.GetRequiredService<IOptions<FraudBanBridgeOptions>>().Value);
    }

    [Fact]
    public void RegistrationDoesNotEnableFraudDetectionOnItsOwn()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddFraudBanBridge()
            .BuildServiceProvider();

        Assert.Null(provider.GetService<IFraudDetector>());
    }

    [Fact]
    public void ConfigureOverloadAppliesTheOptions()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddFraudBanBridge(o => o.BanDuration = TimeSpan.FromMinutes(5))
            .BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<FraudBanBridgeOptions>>().Value;

        Assert.Equal(TimeSpan.FromMinutes(5), options.BanDuration);
    }

    [Fact]
    public void ConfigurationOverloadBindsTheDefaultSection()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SafeWebCore:FraudDetection:RequestBlocking:Enabled"] = "false",
                ["SafeWebCore:FraudDetection:RequestBlocking:BanDuration"] = "00:10:00",
                ["SafeWebCore:FraudDetection:RequestBlocking:BanDetectedScanners"] = "false"
            })
            .Build();

        using var provider = new ServiceCollection()
            .AddLogging()
            .AddFraudBanBridge(configuration)
            .BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<FraudBanBridgeOptions>>().Value;

        Assert.False(options.Enabled);
        Assert.Equal(TimeSpan.FromMinutes(10), options.BanDuration);
        Assert.False(options.BanDetectedScanners);
    }

    [Fact]
    public void RegistrationOverloadsAreGuarded()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(
            () => FraudBanBridgeServiceCollectionExtensions.AddFraudBanBridge(null!));
        Assert.Throws<ArgumentNullException>(
            () => services.AddFraudBanBridge((IConfiguration)null!));
        Assert.Throws<ArgumentNullException>(
            () => services.AddFraudBanBridge((Action<FraudBanBridgeOptions>)null!));
        Assert.Throws<ArgumentException>(
            () => services.AddFraudBanBridge(new ConfigurationBuilder().Build(), " "));
    }
}
