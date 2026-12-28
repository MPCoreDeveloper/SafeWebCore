using System.Net;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.RequestBlocking.Infrastructure;
using SafeWebCore.FraudDetection.RequestBlocking.Options;

namespace SafeWebCore.FraudDetection.RequestBlocking.Tests;

/// <summary>
/// The bridge turns a fraud verdict into a real ban, skips authorized tests, and never invents an address.
/// </summary>
public sealed class FraudBanEventSinkTests
{
    private static readonly IPAddress RequestAddress = IPAddress.Parse("203.0.113.7");

    [Fact]
    public void BlockRequestBansTheCurrentRequestAddress()
    {
        var (sink, store) = FraudBanTestHost.CreateSink();

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(RecommendedAction.BlockRequest));

        Assert.True(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void NoActionDoesNotBan()
    {
        var (sink, store) = FraudBanTestHost.CreateSink();

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(RecommendedAction.StepUpAuthentication, RiskLevel.High));

        Assert.False(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void FingerprintAddressWinsOverTheRequestAddress()
    {
        var (sink, store) = FraudBanTestHost.CreateSink();

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(
            RecommendedAction.BlockRequest,
            fingerprintIpAddress: "198.51.100.9"));

        Assert.True(store.IsBanned(IPAddress.Parse("198.51.100.9")));
        Assert.False(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void MappedIpv6AddressesAreNormalized()
    {
        var (sink, store) = FraudBanTestHost.CreateSink();

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(
            RecommendedAction.BlockRequest,
            fingerprintIpAddress: "::ffff:198.51.100.9"));

        Assert.True(store.IsBanned(IPAddress.Parse("198.51.100.9")));
    }

    [Fact]
    public void WithoutAnAddressNothingIsBanned()
    {
        var (sink, store) = FraudBanTestHost.CreateSink(requestIpAddress: null);

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(RecommendedAction.BlockRequest));

        Assert.False(store.IsBanned(RequestAddress));
        Assert.Equal(0, store.TrackedAddressCount);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void AuthorizedPenTestsAreNeverBanned(bool authorizedPenTest, bool detectionBypassed)
    {
        var (sink, store) = FraudBanTestHost.CreateSink();

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(
            RecommendedAction.BlockRequest,
            scannerDetected: true,
            authorizedPenTest: authorizedPenTest,
            detectionBypassed: detectionBypassed));

        Assert.False(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void AuthorizedPenTestsAreBannedWhenTheSkipIsDisabled()
    {
        var (sink, store) = FraudBanTestHost.CreateSink(new FraudBanBridgeOptions
        {
            SkipAuthorizedPenTests = false
        });

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(
            RecommendedAction.BlockRequest,
            authorizedPenTest: true));

        Assert.True(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void DetectedScannerBansWhenEnabled()
    {
        var (sink, store) = FraudBanTestHost.CreateSink();

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(scannerDetected: true));

        Assert.True(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void DetectedScannerDoesNotBanWhenDisabled()
    {
        var (sink, store) = FraudBanTestHost.CreateSink(new FraudBanBridgeOptions
        {
            BanDetectedScanners = false,
            BanOnBlockRequest = false
        });

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(scannerDetected: true));

        Assert.False(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void MinimumRiskLevelTriggersABan()
    {
        var (sink, store) = FraudBanTestHost.CreateSink(new FraudBanBridgeOptions
        {
            BanOnBlockRequest = false,
            BanDetectedScanners = false,
            MinimumRiskLevel = RiskLevel.Critical
        });

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(riskLevel: RiskLevel.Critical, suspicionScore: 90));

        Assert.True(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void UnsetRiskThresholdNeverTriggers()
    {
        var (sink, store) = FraudBanTestHost.CreateSink(new FraudBanBridgeOptions
        {
            BanOnBlockRequest = false,
            BanDetectedScanners = false
        });

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(riskLevel: RiskLevel.Critical, suspicionScore: 100));

        Assert.False(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void MinimumSuspicionScoreTriggersABan()
    {
        var (sink, store) = FraudBanTestHost.CreateSink(new FraudBanBridgeOptions
        {
            BanOnBlockRequest = false,
            BanDetectedScanners = false,
            MinimumSuspicionScore = 70
        });

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(suspicionScore: 70));

        Assert.True(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void DisabledBridgeNeverBans()
    {
        var (sink, store) = FraudBanTestHost.CreateSink(new FraudBanBridgeOptions { Enabled = false });

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(RecommendedAction.BlockRequest, scannerDetected: true));

        Assert.False(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void BanExpiresAfterTheConfiguredDuration()
    {
        var timeProvider = new ManualTimeProvider();
        var (sink, store) = FraudBanTestHost.CreateSink(
            new FraudBanBridgeOptions { BanDuration = TimeSpan.FromMinutes(10) },
            timeProvider);

        sink.OnFraudEvent(FraudBanTestHost.CreateEvent(RecommendedAction.BlockRequest));
        Assert.True(store.IsBanned(RequestAddress));

        timeProvider.Advance(TimeSpan.FromMinutes(11));

        Assert.False(store.IsBanned(RequestAddress));
    }

    [Fact]
    public void NullEventIsRejected()
    {
        var (sink, _) = FraudBanTestHost.CreateSink();

        Assert.Throws<ArgumentNullException>(() => sink.OnFraudEvent(null!));
    }

    [Theory]
    [InlineData(RecommendedAction.BlockRequest, RiskLevel.Low, false, 0, "BlockRequest")]
    [InlineData(RecommendedAction.NoAction, RiskLevel.Critical, false, 0, "Risk=Critical")]
    [InlineData(RecommendedAction.NoAction, RiskLevel.Low, true, 0, "Scanner")]
    [InlineData(RecommendedAction.NoAction, RiskLevel.Low, false, 80, "Score=80")]
    [InlineData(RecommendedAction.Monitor, RiskLevel.Medium, false, 10, null)]
    public void BanReasonFollowsTheDocumentedOrder(
        RecommendedAction action,
        RiskLevel risk,
        bool scanner,
        int score,
        string? expected)
    {
        var options = new FraudBanBridgeOptions
        {
            MinimumRiskLevel = RiskLevel.High,
            MinimumSuspicionScore = 70
        };
        var report = new FraudReport
        {
            RecommendedAction = action,
            Risk = new RiskScore { Level = risk },
            IsPenTestScannerDetected = scanner,
            SuspicionScore = score
        };

        Assert.Equal(expected, FraudBanEventSink.ResolveBanReason(report, options));
    }
}
