using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// The neutral-options path (travel mode, device fingerprinting) and the defensive null-collection defaults.
/// </summary>
public sealed class SuspicionScorerNeutralAndDefensiveTests
{
    private static GeoCulturalConsistencyOptions TravelOptions(
        bool enableTravelMode = true,
        bool enableDeviceFingerprinting = true) => new()
        {
            ExpectedCountries = ["NL"],
            KnownTravelCountries = ["TR"],
            InconsistentTimezones = ["Europe/Moscow"],
            TravelTimezones = ["Europe/Istanbul"],
            InconsistentLanguageCodes = ["ru"],
            EnableTravelMode = enableTravelMode,
            EnableDeviceFingerprinting = enableDeviceFingerprinting,
        };

    [Fact]
    public void NeutralScorerAppliesTravelCountry()
    {
        var (score, triggers) = new SuspicionScorer(TravelOptions())
            .Evaluate(new ClientFingerprintData { ResolvedCountryCode = "TR" });

        Assert.Equal(5, score);
        Assert.Contains(FraudTrigger.IpVacationCountry, triggers);
    }

    [Fact]
    public void NeutralScorerAppliesTravelTimezone()
    {
        var (score, triggers) = new SuspicionScorer(TravelOptions())
            .Evaluate(new ClientFingerprintData { SystemTimezone = "Europe/Istanbul" });

        Assert.Equal(5, score);
        Assert.Contains(FraudTrigger.TimezoneVacation, triggers);
    }

    [Fact]
    public void NeutralScorerTravelModeDisabledTreatsVacationCountryAsFullPenalty()
    {
        var (score, triggers) = new SuspicionScorer(TravelOptions(enableTravelMode: false))
            .Evaluate(new ClientFingerprintData { ResolvedCountryCode = "TR" });

        Assert.Equal(20, score);
        Assert.Contains(FraudTrigger.IpNonWestern, triggers);
        Assert.DoesNotContain(FraudTrigger.IpVacationCountry, triggers);
    }

    [Fact]
    public void NeutralScorerTravelModeDisabledIgnoresTravelTimezone()
    {
        var (score, triggers) = new SuspicionScorer(TravelOptions(enableTravelMode: false))
            .Evaluate(new ClientFingerprintData { SystemTimezone = "Europe/Istanbul" });

        Assert.Equal(0, score);
        Assert.DoesNotContain(FraudTrigger.TimezoneVacation, triggers);
    }

    [Fact]
    public void NeutralScorerDeviceFingerprintingDisabledSkipsFonts()
    {
        var (score, _) = new SuspicionScorer(TravelOptions(enableDeviceFingerprinting: false))
            .Evaluate(new ClientFingerprintData { HasCyrillicFontSupport = true });

        Assert.Equal(0, score);
    }

    [Fact]
    public void WesternScorerToleratesNullCollections()
    {
        var scorer = new SuspicionScorer(new WesternDetectorOptions
        {
            AllowedCountries = null!,
            KnownVacationCountries = null!,
            SuspiciousTimezones = null!,
            VacationTimezones = null!,
            NonWesternLanguageCodes = null!,
        });

        var exception = Record.Exception(() =>
        {
            _ = scorer.Evaluate(new ClientFingerprintData
            {
                ResolvedCountryCode = "XX",
                SystemTimezone = "TZ",
                BrowserLanguages = ["zz"],
            });
        });

        Assert.Null(exception);
    }

    [Fact]
    public void NeutralScorerToleratesNullCollections()
    {
        var scorer = new SuspicionScorer(new GeoCulturalConsistencyOptions
        {
            ExpectedCountries = null!,
            KnownTravelCountries = null!,
            InconsistentTimezones = null!,
            TravelTimezones = null!,
            InconsistentLanguageCodes = null!,
        });

        var exception = Record.Exception(() =>
        {
            _ = scorer.Evaluate(new ClientFingerprintData
            {
                ResolvedCountryCode = "XX",
                SystemTimezone = "TZ",
                BrowserLanguages = ["zz"],
            });
        });

        Assert.Null(exception);
    }

    [Fact]
    public void WesternScorerWithNullOptionsStillScoresFonts()
    {
        var (score, _) = new SuspicionScorer((WesternDetectorOptions)null!)
            .Evaluate(new ClientFingerprintData { HasCyrillicFontSupport = true });

        Assert.Equal(20, score);
    }

    [Fact]
    public void NeutralScorerWithNullOptionsStillScoresFonts()
    {
        var (score, _) = new SuspicionScorer((GeoCulturalConsistencyOptions)null!)
            .Evaluate(new ClientFingerprintData { HasCyrillicFontSupport = true });

        Assert.Equal(20, score);
    }
}
