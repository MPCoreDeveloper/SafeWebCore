using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Integration behaviour of <see cref="Detection.GeoCulturalConsistencyDetector"/>: bypass, pen-test
/// escalation, notifications, event dispatch, geo-IP enrichment and tenant resolution.
/// </summary>
public sealed class GeoCulturalConsistencyDetectorIntegrationTests
{
    [Fact]
    public void AuthorizedPenTestHeaderReturnsBypassReport()
    {
        var report = GeoDetectorFactory.Create().Analyze(
            GeoDetectorFactory.Data(headers: PenTestOptionsFactory.Headers(("X-PenTest-Authorized", "x"))));

        Assert.True(report.IsAuthorizedPenTest);
        Assert.True(report.IsDetectionBypassed);
        Assert.Equal(0, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Clean, report.Verdict);
        Assert.Contains(FraudTrigger.PenTestBypassAuthorized, report.Triggers);
    }

    [Fact]
    public void PenTestScannerIsFlaggedAndEscalatesTheAction()
    {
        var report = GeoDetectorFactory.Create(enableGeo: false, enablePenTest: true).Analyze(
            GeoDetectorFactory.Data(headers: PenTestOptionsFactory.Headers(("X-ZAP-Initiator", "3"))));

        Assert.True(report.IsPenTestScannerDetected);
        Assert.Equal(RecommendedAction.BlockRequest, report.RecommendedAction);
        Assert.False(report.PenTestAuthorizationEmailSent);
        Assert.Equal(0, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Clean, report.Verdict);
    }

    [Fact]
    public void PenTestScannerSendsNotificationWhenEnabled()
    {
        var penTest = PenTestOptionsFactory.Create(sendAuthorizationCheckEmail: true);
        penTest.AuthorizationCheckRecipients.Add("soc@example.com");
        var sender = new RecordingPenTestSender();

        var report = GeoDetectorFactory.Create(enableGeo: false, enablePenTest: true, penTest: penTest, sender: sender)
            .Analyze(GeoDetectorFactory.Data(headers: PenTestOptionsFactory.Headers(("X-ZAP-Initiator", "3"))));

        Assert.True(report.IsPenTestScannerDetected);
        Assert.True(report.PenTestAuthorizationEmailSent);
        Assert.Single(sender.Notifications);
    }

    [Fact]
    public void DispatchesAFraudEventWithoutFingerprintAndWithTheClockTimestamp()
    {
        var start = new DateTimeOffset(2026, 1, 1, 9, 30, 0, TimeSpan.Zero);
        var clock = new ManualTimeProvider(start);
        var dispatcher = new RecordingFraudEventDispatcher();

        var report = GeoDetectorFactory.Create(dispatcher: dispatcher, clock: clock)
            .Analyze(GeoDetectorFactory.Data(country: "NL"));

        Assert.NotNull(dispatcher.LastEvent);
        var evt = dispatcher.LastEvent;
        Assert.Same(report, evt.Report);
        Assert.Null(evt.Fingerprint);
        Assert.Equal(start, evt.Timestamp);
    }

    [Fact]
    public void EnrichesFromGeoIpWhenTheCountryIsMissing()
    {
        var geoIp = new StubGeoIpService("RU", "Europe/Moscow");

        var report = GeoDetectorFactory.Create(geoIp: geoIp).Analyze(GeoDetectorFactory.Data(ip: "1.2.3.4"));

        Assert.Equal(45, report.SuspicionScore);
        Assert.True(report.IsNotInExpectedRegion);
        Assert.Equal(1, geoIp.CountryLookups);
        Assert.Equal(1, geoIp.TimezoneLookups);
    }

    [Fact]
    public void DoesNotLookUpTheCountryWhenItIsAlreadyResolved()
    {
        var geoIp = new StubGeoIpService("RU", "Europe/Moscow");

        var report = GeoDetectorFactory.Create(geoIp: geoIp).Analyze(GeoDetectorFactory.Data(country: "NL", ip: "1.2.3.4"));

        Assert.Equal(0, geoIp.CountryLookups);
        Assert.Equal(1, geoIp.TimezoneLookups);
        Assert.Equal(40, report.SuspicionScore);
    }

    [Fact]
    public void PassesTheTenantToTheOptionsResolver()
    {
        var resolver = new StubOptionsResolver(new FraudDetectionOptions
        {
            EnableGeoCulturalConsistency = true,
            EnablePenTestDetection = false,
            GeoCulturalConsistency = GeoDetectorFactory.Options(),
        });

        GeoDetectorFactory.Create(resolver: resolver)
            .Analyze(GeoDetectorFactory.Data(country: "NL", tenantId: "t9"));

        Assert.Equal("t9", resolver.LastTenantId);
    }
}
