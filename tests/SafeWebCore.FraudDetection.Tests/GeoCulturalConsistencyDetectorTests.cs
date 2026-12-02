using SafeWebCore.FraudDetection.Models;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Verdict and report behaviour of <see cref="Detection.GeoCulturalConsistencyDetector"/>.
/// </summary>
public sealed class GeoCulturalConsistencyDetectorTests
{
    [Fact]
    public void CleanWhenOnlyTheExpectedCountryIsObserved()
    {
        var report = GeoDetectorFactory.Create().Analyze(GeoDetectorFactory.Data(country: "NL"));

        Assert.Equal(0, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Clean, report.Verdict);
        Assert.Equal(RecommendedAction.NoAction, report.RecommendedAction);
        Assert.Equal(RiskLevel.Low, report.Risk.Level);
        Assert.False(report.IsRegionImpersonation);
        Assert.False(report.IsFakeWestern);
        Assert.False(report.IsNotInExpectedRegion);
        Assert.False(report.IsNotInWesternCountry);
        Assert.False(report.IsPenTestScannerDetected);
        Assert.False(report.IsAuthorizedPenTest);
        Assert.False(report.IsDetectionBypassed);
    }

    [Fact]
    public void SuspiciousWhenExpectedCountryHasInconsistentTimezone()
    {
        var report = GeoDetectorFactory.Create()
            .Analyze(GeoDetectorFactory.Data(country: "NL", timezone: "Europe/Moscow"));

        Assert.Equal(40, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Suspicious, report.Verdict);
        Assert.Equal(RecommendedAction.Monitor, report.RecommendedAction);
        Assert.NotEmpty(report.Triggers);
    }

    [Fact]
    public void HighlySuspiciousWhenExpectedCountryHasInconsistentTimezoneAndLanguage()
    {
        var report = GeoDetectorFactory.Create().Analyze(
            GeoDetectorFactory.Data(country: "NL", timezone: "Europe/Moscow", languages: ["ru-RU"]));

        Assert.Equal(70, report.SuspicionScore);
        Assert.Equal(FraudVerdict.HighlySuspicious, report.Verdict);
        Assert.Equal(RecommendedAction.StepUpAuthentication, report.RecommendedAction);
    }

    [Fact]
    public void RegionImpersonationWhenStrongInconsistencyIsObserved()
    {
        var report = GeoDetectorFactory.Create().Analyze(GeoDetectorFactory.Data(
            country: "RU",
            timezone: "Europe/Moscow",
            languages: ["ru-RU"],
            acceptLanguage: "ru-RU",
            cyrillic: true));

        Assert.Equal(90, report.SuspicionScore);
        Assert.Equal(FraudVerdict.RegionImpersonation, report.Verdict);
        Assert.Equal(RecommendedAction.BlockRequest, report.RecommendedAction);
        Assert.True(report.IsRegionImpersonation);
        Assert.True(report.IsFakeWestern);
        Assert.True(report.IsNotInExpectedRegion);
        Assert.True(report.IsNotInWesternCountry);
        Assert.Equal(RiskLevel.Critical, report.Risk.Level);
        Assert.Equal(90, report.Risk.Score);
    }

    [Fact]
    public void IsNotInExpectedRegionIsFalseWhenCountryIsMissing()
    {
        var report = GeoDetectorFactory.Create().Analyze(GeoDetectorFactory.Data(timezone: "Europe/Moscow"));

        Assert.Equal(25, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Clean, report.Verdict);
        Assert.False(report.IsNotInExpectedRegion);
    }

    [Fact]
    public void GeoDisabledStaysCleanEvenForInconsistentSignals()
    {
        var report = GeoDetectorFactory.Create(enableGeo: false).Analyze(
            GeoDetectorFactory.Data(country: "RU", timezone: "Europe/Moscow", languages: ["ru-RU"]));

        Assert.Equal(0, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Clean, report.Verdict);
        Assert.Equal(RecommendedAction.NoAction, report.RecommendedAction);
        Assert.False(report.IsNotInExpectedRegion);
    }

    [Fact]
    public void TenantIdIsPropagatedToTheReport()
    {
        var report = GeoDetectorFactory.Create().Analyze(GeoDetectorFactory.Data(country: "NL", tenantId: "t9"));

        Assert.Equal("t9", report.TenantId);
    }
}
