using Microsoft.Extensions.Logging.Abstractions;
using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

using ExtOptions = Microsoft.Extensions.Options.Options;

#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Direct-options and legacy constructors, the debug-logging branch and the dispatch timestamp.
/// </summary>
public sealed class DetectorConstructorAndLoggingTests
{
    [Fact]
    public void GeoDirectConstructorComputesVerdictFromItsOptions()
    {
        var detector = new GeoCulturalConsistencyDetector(
            new GeoCulturalConsistencyOptions
            {
                ExpectedCountries = ["NL"],
                InconsistentTimezones = ["Europe/Moscow"],
                InconsistentLanguageCodes = ["ru"],
            },
            NullLogger<GeoCulturalConsistencyDetector>.Instance);

        var report = detector.Analyze(GeoDetectorFactory.Data(country: "RU", timezone: "Europe/Moscow"));

        Assert.Equal(45, report.SuspicionScore);
        Assert.Equal(FraudVerdict.Suspicious, report.Verdict);
        Assert.False(report.IsAuthorizedPenTest);
        Assert.False(report.IsDetectionBypassed);
    }

    [Fact]
    public void GeoDirectConstructorDisablesPenTestDetection()
    {
        var detector = new GeoCulturalConsistencyDetector(
            new GeoCulturalConsistencyOptions { ExpectedCountries = ["NL"] },
            NullLogger<GeoCulturalConsistencyDetector>.Instance);

        var report = detector.Analyze(
            GeoDetectorFactory.Data(headers: PenTestOptionsFactory.Headers(("X-ZAP-Initiator", "3"))));

        Assert.False(report.IsPenTestScannerDetected);
    }

    [Fact]
    public void WesternLegacyConstructorUsesTheProvidedOptions()
    {
        var legacy = new WesternDetectorOptions
        {
            AllowedCountries = ["NL"],
            SuspiciousTimezones = ["Europe/Moscow"],
            NonWesternLanguageCodes = ["ru"],
        };

        var detector = new WesternImpersonationDetector(
            ExtOptions.Create(legacy),
            NullLogger<WesternImpersonationDetector>.Instance);

        // "US" is allowed by the default set but not by the provided one, so the custom set must be used.
        var report = detector.Analyze(GeoDetectorFactory.Data(country: "US"));

        Assert.Equal(20, report.SuspicionScore);
    }

    [Fact]
    public void WesternLegacyConstructorComputesStrongVerdict()
    {
        var detector = new WesternImpersonationDetector(
            ExtOptions.Create(new WesternDetectorOptions { AllowedCountries = ["NL"] }),
            NullLogger<WesternImpersonationDetector>.Instance);

        var report = detector.Analyze(GeoDetectorFactory.Data(
            country: "RU",
            timezone: "Europe/Moscow",
            languages: ["ru-RU"],
            acceptLanguage: "ru-RU",
            cyrillic: true));

        Assert.Equal(90, report.SuspicionScore);
        Assert.Equal(FraudVerdict.RegionImpersonation, report.Verdict);
        Assert.True(report.IsFakeWestern);
        Assert.False(report.IsAuthorizedPenTest);
        Assert.False(report.IsDetectionBypassed);
    }

    [Fact]
    public void WesternLegacyConstructorDisablesPenTestDetection()
    {
        var detector = new WesternImpersonationDetector(
            ExtOptions.Create(new WesternDetectorOptions()),
            NullLogger<WesternImpersonationDetector>.Instance);

        var report = detector.Analyze(
            GeoDetectorFactory.Data(headers: PenTestOptionsFactory.Headers(("X-ZAP-Initiator", "3"))));

        Assert.False(report.IsPenTestScannerDetected);
    }

    [Fact]
    public void GeoEmitsADebugLogWhenLoggingIsEnabled()
    {
        var logger = new CapturingLogger<GeoCulturalConsistencyDetector>();
        var options = new FraudDetectionOptions
        {
            EnableGeoCulturalConsistency = true,
            EnablePenTestDetection = false,
            GeoCulturalConsistency = GeoDetectorFactory.Options(),
            PenTestDetection = new PenTestDetectionOptions { SendAuthorizationCheckEmail = false },
        };
        var detector = new GeoCulturalConsistencyDetector(
            new StubOptionsResolver(options), logger, new RecordingPenTestSender(), null, null,
            new RecordingFraudEventDispatcher());

        detector.Analyze(GeoDetectorFactory.Data(country: "NL"));

        Assert.Contains(logger.Messages, message => message.Contains("Fraud analysis complete", StringComparison.Ordinal));
    }

    [Fact]
    public void WesternEmitsADebugLogWhenLoggingIsEnabled()
    {
        var logger = new CapturingLogger<WesternImpersonationDetector>();
        var options = new FraudDetectionOptions
        {
            EnableWesternImpersonation = true,
            EnableGeoCulturalConsistency = false,
            EnablePenTestDetection = false,
            WesternImpersonation = new WesternDetectorOptions { AllowedCountries = ["NL"] },
            PenTestDetection = new PenTestDetectionOptions { SendAuthorizationCheckEmail = false },
        };
        var detector = new WesternImpersonationDetector(
            new StubOptionsResolver(options), logger, new RecordingPenTestSender(), null, null,
            new RecordingFraudEventDispatcher());

        detector.Analyze(GeoDetectorFactory.Data(country: "NL"));

        Assert.Contains(logger.Messages, message => message.Contains("Fraud analysis complete", StringComparison.Ordinal));
    }

    [Fact]
    public void WesternDispatchTimestampUsesTheInjectedClock()
    {
        var start = new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero);
        var clock = new ManualTimeProvider(start);
        var dispatcher = new RecordingFraudEventDispatcher();
        var options = new FraudDetectionOptions
        {
            EnableWesternImpersonation = true,
            EnableGeoCulturalConsistency = false,
            EnablePenTestDetection = false,
            WesternImpersonation = new WesternDetectorOptions { AllowedCountries = ["NL"] },
            PenTestDetection = new PenTestDetectionOptions { SendAuthorizationCheckEmail = false },
        };
        var detector = new WesternImpersonationDetector(
            new StubOptionsResolver(options), NullLogger<WesternImpersonationDetector>.Instance,
            new RecordingPenTestSender(), null, clock, dispatcher);

        detector.Analyze(GeoDetectorFactory.Data(country: "NL"));

        Assert.NotNull(dispatcher.LastEvent);
        Assert.Equal(start, dispatcher.LastEvent.Timestamp);
    }
}
