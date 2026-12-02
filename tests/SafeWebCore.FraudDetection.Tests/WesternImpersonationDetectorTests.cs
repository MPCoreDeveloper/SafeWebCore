using Microsoft.Extensions.Logging.Abstractions;
using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Behaviour of the legacy <see cref="WesternImpersonationDetector"/>: verdicts, the legacy report
/// mapping, bypass, pen-test escalation, event dispatch, enrichment and tenant resolution.
/// </summary>
public sealed class WesternImpersonationDetectorTests
{
    private static ClientFingerprintData Data(
        string? country = null,
        string? timezone = null,
        IReadOnlyList<string>? languages = null,
        string? acceptLanguage = null,
        bool cyrillic = false,
        string? ip = null,
        string? tenantId = null,
        IReadOnlyDictionary<string, string>? headers = null) => new()
        {
            ResolvedCountryCode = country,
            SystemTimezone = timezone,
            BrowserLanguages = languages ?? [],
            AcceptLanguage = acceptLanguage,
            HasCyrillicFontSupport = cyrillic,
            IpAddress = ip,
            TenantId = tenantId,
            RequestHeaders = headers ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
        };

    private static WesternImpersonationDetector Create(
        bool enableWestern = true,
        bool enablePenTest = false,
        PenTestDetectionOptions? penTest = null,
        StubGeoIpService? geoIp = null,
        RecordingPenTestSender? sender = null,
        RecordingFraudEventDispatcher? dispatcher = null,
        TimeProvider? clock = null,
        StubOptionsResolver? resolver = null)
    {
        var options = new FraudDetectionOptions
        {
            EnableWesternImpersonation = enableWestern,
            EnableGeoCulturalConsistency = false,
            EnablePenTestDetection = enablePenTest,
            WesternImpersonation = new WesternDetectorOptions
            {
                AllowedCountries = ["NL"],
                SuspiciousTimezones = ["Europe/Moscow"],
                NonWesternLanguageCodes = ["ru"],
            },
            PenTestDetection = penTest ?? new PenTestDetectionOptions(),
        };

        return new WesternImpersonationDetector(
            resolver ?? new StubOptionsResolver(options),
            NullLogger<WesternImpersonationDetector>.Instance,
            sender ?? new RecordingPenTestSender(),
            geoIp,
            clock,
            dispatcher);
    }

    [Fact]
    public void CleanWhenOnlyTheExpectedCountryIsObserved()
    {
        var report = Create().Analyze(Data(country: "NL"));

        Assert.Equal(0, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Clean, report.Verdict);
        Assert.Equal(RecommendedAction.NoAction, report.RecommendedAction);
        Assert.False(report.IsFakeWestern);
        Assert.False(report.IsNotInWesternCountry);
        Assert.False(report.IsAuthorizedPenTest);
        Assert.False(report.IsDetectionBypassed);
    }

    [Fact]
    public void SuspiciousWhenExpectedCountryHasInconsistentTimezone()
    {
        var report = Create().Analyze(Data(country: "NL", timezone: "Europe/Moscow"));

        Assert.Equal(40, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Suspicious, report.Verdict);
        Assert.Equal(RecommendedAction.Monitor, report.RecommendedAction);
        Assert.False(report.IsFakeWestern);
        Assert.NotEmpty(report.Triggers);
    }

    [Fact]
    public void RegionImpersonationWhenStrongInconsistencyIsObserved()
    {
        var report = Create().Analyze(Data(
            country: "RU",
            timezone: "Europe/Moscow",
            languages: ["ru-RU"],
            acceptLanguage: "ru-RU",
            cyrillic: true));

        Assert.Equal(90, report.SuspicionScore);
        Assert.Equal(FraudVerdict.RegionImpersonation, report.Verdict);
        Assert.Equal(RecommendedAction.BlockRequest, report.RecommendedAction);
        Assert.True(report.IsFakeWestern);
        Assert.True(report.IsNotInWesternCountry);
        Assert.Equal(RiskLevel.Critical, report.Risk.Level);
    }

    [Fact]
    public void WesternDisabledStaysClean()
    {
        var report = Create(enableWestern: false)
            .Analyze(Data(country: "RU", timezone: "Europe/Moscow", languages: ["ru-RU"]));

        Assert.Equal(0, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Clean, report.Verdict);
        Assert.False(report.IsNotInWesternCountry);
    }

    [Fact]
    public void AuthorizedPenTestHeaderReturnsBypassReport()
    {
        var report = Create().Analyze(
            Data(headers: PenTestOptionsFactory.Headers(("X-PenTest-Authorized", "x"))));

        Assert.True(report.IsAuthorizedPenTest);
        Assert.True(report.IsDetectionBypassed);
        Assert.Equal(0, report.SuspicionScore);
    }

    [Fact]
    public void PenTestScannerIsFlaggedAndEscalatesTheAction()
    {
        var report = Create(enableWestern: false, enablePenTest: true).Analyze(
            Data(headers: PenTestOptionsFactory.Headers(("X-ZAP-Initiator", "3"))));

        Assert.True(report.IsPenTestScannerDetected);
        Assert.Equal(RecommendedAction.BlockRequest, report.RecommendedAction);
    }

    [Fact]
    public void DispatchesAFraudEventWithoutFingerprint()
    {
        var dispatcher = new RecordingFraudEventDispatcher();

        var report = Create(dispatcher: dispatcher).Analyze(Data(country: "NL"));

        Assert.NotNull(dispatcher.LastEvent);
        var evt = dispatcher.LastEvent;
        Assert.Same(report, evt.Report);
        Assert.Null(evt.Fingerprint);
    }

    [Fact]
    public void EnrichesFromGeoIpWhenTheCountryIsMissing()
    {
        var report = Create(geoIp: new StubGeoIpService("RU", "Europe/Moscow"))
            .Analyze(Data(ip: "1.2.3.4"));

        Assert.Equal(45, report.SuspicionScore);
        Assert.True(report.IsNotInWesternCountry);
    }

    [Fact]
    public void PassesTheTenantToTheOptionsResolver()
    {
        var resolver = new StubOptionsResolver(new FraudDetectionOptions
        {
            EnableWesternImpersonation = true,
            EnableGeoCulturalConsistency = false,
            EnablePenTestDetection = false,
            WesternImpersonation = new WesternDetectorOptions { AllowedCountries = ["NL"] },
        });

        Create(resolver: resolver).Analyze(Data(country: "NL", tenantId: "t9"));

        Assert.Equal("t9", resolver.LastTenantId);
    }
}
