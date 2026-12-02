using Microsoft.Extensions.Logging.Abstractions;
using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Pins the inclusive verdict thresholds (<c>&gt;=</c>) of both detectors by placing a score exactly on each threshold.
/// </summary>
public sealed class DetectorBoundaryVerdictTests
{
    private static GeoCulturalConsistencyDetector GeoDetector(int medium, int high, int highInconsistency)
    {
        var geo = new GeoCulturalConsistencyOptions
        {
            ExpectedCountries = ["NL"],
            InconsistentTimezones = ["Europe/Moscow"],
            InconsistentLanguageCodes = ["ru"],
            MediumSuspicionThreshold = medium,
            HighSuspicionThreshold = high,
            HighInconsistencyThreshold = highInconsistency,
        };
        var options = new FraudDetectionOptions
        {
            EnableGeoCulturalConsistency = true,
            EnablePenTestDetection = false,
            GeoCulturalConsistency = geo,
            PenTestDetection = new PenTestDetectionOptions { SendAuthorizationCheckEmail = false },
        };
        return new GeoCulturalConsistencyDetector(
            new StubOptionsResolver(options),
            NullLogger<GeoCulturalConsistencyDetector>.Instance,
            new RecordingPenTestSender(),
            null,
            null,
            new RecordingFraudEventDispatcher());
    }

    private static WesternImpersonationDetector WesternDetector(int medium, int high, int fakeWestern)
    {
        var western = new WesternDetectorOptions
        {
            AllowedCountries = ["NL"],
            SuspiciousTimezones = ["Europe/Moscow"],
            NonWesternLanguageCodes = ["ru"],
            MediumSuspicionThreshold = medium,
            HighSuspicionThreshold = high,
            FakeWesternThreshold = fakeWestern,
        };
        var options = new FraudDetectionOptions
        {
            EnableWesternImpersonation = true,
            EnableGeoCulturalConsistency = false,
            EnablePenTestDetection = false,
            WesternImpersonation = western,
            PenTestDetection = new PenTestDetectionOptions { SendAuthorizationCheckEmail = false },
        };
        return new WesternImpersonationDetector(
            new StubOptionsResolver(options),
            NullLogger<WesternImpersonationDetector>.Instance,
            new RecordingPenTestSender(),
            null,
            null,
            new RecordingFraudEventDispatcher());
    }

    // NL (expected) + Europe/Moscow timezone scores exactly 40 (25 + 15 timezone-only bonus).

    [Fact]
    public void GeoMediumThresholdIsInclusive()
    {
        var report = GeoDetector(40, 90, 95).Analyze(
            GeoDetectorFactory.Data(country: "NL", timezone: "Europe/Moscow"));

        Assert.Equal(40, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Suspicious, report.Verdict);
    }

    [Fact]
    public void GeoHighThresholdIsInclusive()
    {
        var report = GeoDetector(10, 40, 95).Analyze(
            GeoDetectorFactory.Data(country: "NL", timezone: "Europe/Moscow"));

        Assert.Equal(FraudVerdict.HighlySuspicious, report.Verdict);
    }

    [Fact]
    public void GeoHighInconsistencyThresholdIsInclusive()
    {
        var report = GeoDetector(10, 20, 40).Analyze(
            GeoDetectorFactory.Data(country: "NL", timezone: "Europe/Moscow"));

        Assert.Equal(FraudVerdict.RegionImpersonation, report.Verdict);
    }

    [Fact]
    public void WesternMediumThresholdIsInclusive()
    {
        var report = WesternDetector(40, 90, 95).Analyze(
            GeoDetectorFactory.Data(country: "NL", timezone: "Europe/Moscow"));

        Assert.Equal(FraudVerdict.Suspicious, report.Verdict);
    }

    [Fact]
    public void WesternHighThresholdIsInclusive()
    {
        var report = WesternDetector(10, 40, 95).Analyze(
            GeoDetectorFactory.Data(country: "NL", timezone: "Europe/Moscow"));

        Assert.Equal(FraudVerdict.HighlySuspicious, report.Verdict);
    }

    [Fact]
    public void WesternFakeWesternThresholdIsInclusive()
    {
        var report = WesternDetector(10, 20, 40).Analyze(
            GeoDetectorFactory.Data(country: "NL", timezone: "Europe/Moscow"));

        Assert.Equal(FraudVerdict.RegionImpersonation, report.Verdict);
    }
}
