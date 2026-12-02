using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

// These tests intentionally exercise the legacy WesternDetectorOptions path to pin the scoring
// weights that the mutation baseline showed were untested.
#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Pins the per-signal score weights and the cross-signal inconsistency bonuses of the internal
/// <see cref="SuspicionScorer"/>, so a changed weight fails a test instead of silently shifting verdicts.
/// </summary>
public sealed class SuspicionScorerTests
{
    private static SuspicionScorer CreateWesternScorer(
        bool enableTravelMode = true,
        bool enableDeviceFingerprinting = true) =>
        new(new WesternDetectorOptions
        {
            AllowedCountries = ["NL"],
            KnownVacationCountries = ["TR"],
            SuspiciousTimezones = ["Europe/Moscow"],
            VacationTimezones = ["Europe/Istanbul"],
            NonWesternLanguageCodes = ["ru"],
            EnableTravelMode = enableTravelMode,
            EnableDeviceFingerprinting = enableDeviceFingerprinting,
        });

    [Fact]
    public void EvaluateExpectedCountryOnlyScoresZero()
    {
        var (score, triggers) = CreateWesternScorer()
            .Evaluate(new ClientFingerprintData { ResolvedCountryCode = "NL" });

        Assert.Equal(0, score);
        Assert.Empty(triggers);
    }

    [Fact]
    public void EvaluateNonWesternCountryAddsTwenty()
    {
        var (score, triggers) = CreateWesternScorer()
            .Evaluate(new ClientFingerprintData { ResolvedCountryCode = "RU" });

        Assert.Equal(20, score);
        Assert.Contains(FraudTrigger.IpNonWestern, triggers);
    }

    [Fact]
    public void EvaluateVacationCountryAddsFive()
    {
        var (score, triggers) = CreateWesternScorer()
            .Evaluate(new ClientFingerprintData { ResolvedCountryCode = "TR" });

        Assert.Equal(5, score);
        Assert.Contains(FraudTrigger.IpVacationCountry, triggers);
    }

    [Fact]
    public void EvaluateTravelModeDisabledTreatsVacationCountryAsFullPenalty()
    {
        var (score, triggers) = CreateWesternScorer(enableTravelMode: false)
            .Evaluate(new ClientFingerprintData { ResolvedCountryCode = "TR" });

        Assert.Equal(20, score);
        Assert.Contains(FraudTrigger.IpNonWestern, triggers);
        Assert.DoesNotContain(FraudTrigger.IpVacationCountry, triggers);
    }

    [Fact]
    public void EvaluateInconsistentTimezoneAddsTwentyFive()
    {
        var (score, triggers) = CreateWesternScorer()
            .Evaluate(new ClientFingerprintData { SystemTimezone = "Europe/Moscow" });

        Assert.Equal(25, score);
        Assert.Contains(FraudTrigger.TimezoneNonWestern, triggers);
    }

    [Fact]
    public void EvaluateVacationTimezoneAddsFive()
    {
        var (score, triggers) = CreateWesternScorer()
            .Evaluate(new ClientFingerprintData { SystemTimezone = "Europe/Istanbul" });

        Assert.Equal(5, score);
        Assert.Contains(FraudTrigger.TimezoneVacation, triggers);
    }

    [Fact]
    public void EvaluateBrowserLanguageAddsFifteen()
    {
        var (score, triggers) = CreateWesternScorer()
            .Evaluate(new ClientFingerprintData { BrowserLanguages = ["ru-RU"] });

        Assert.Equal(15, score);
        Assert.Contains(FraudTrigger.BrowserLanguageNonWestern, triggers);
    }

    [Fact]
    public void EvaluateAcceptLanguageAddsTen()
    {
        var (score, triggers) = CreateWesternScorer()
            .Evaluate(new ClientFingerprintData { AcceptLanguage = "ru-RU,ru;q=0.9" });

        Assert.Equal(10, score);
        Assert.Contains(FraudTrigger.AcceptLanguageNonWestern, triggers);
    }

    [Fact]
    public void EvaluateFontSignalsAddTheirWeights()
    {
        var (score, triggers) = CreateWesternScorer().Evaluate(new ClientFingerprintData
        {
            HasCyrillicFontSupport = true,
            HasArabicFontSupport = true,
            HasCjkFontSupport = true,
            HasDevanagariSupport = true,
        });

        // Cyrillic 20 + Arabic 20 + CJK 15 + Devanagari 15 = 70.
        Assert.Equal(70, score);
        Assert.Contains(FraudTrigger.FontCyrillic, triggers);
        Assert.Contains(FraudTrigger.FontArabic, triggers);
        Assert.Contains(FraudTrigger.FontCjk, triggers);
        Assert.Contains(FraudTrigger.FontDevanagari, triggers);
    }

    [Fact]
    public void EvaluateDeviceFingerprintingDisabledSkipsFontSignals()
    {
        var (score, triggers) = CreateWesternScorer(enableDeviceFingerprinting: false)
            .Evaluate(new ClientFingerprintData { HasCyrillicFontSupport = true });

        Assert.Equal(0, score);
        Assert.Empty(triggers);
    }

    [Fact]
    public void EvaluateFullInconsistencyBonusWhenExpectedIpHasTimezoneAndLanguage()
    {
        var (score, triggers) = CreateWesternScorer().Evaluate(new ClientFingerprintData
        {
            ResolvedCountryCode = "NL",
            SystemTimezone = "Europe/Moscow",
            BrowserLanguages = ["ru-RU"],
        });

        // Timezone 25 + browser language 15 + full inconsistency bonus 30 = 70.
        Assert.Equal(70, score);
        Assert.Contains(FraudTrigger.TimezoneNonWestern, triggers);
        Assert.Contains(FraudTrigger.BrowserLanguageNonWestern, triggers);
        Assert.Contains(FraudTrigger.InconsistencyIpLanguageAndTimezone, triggers);
    }

    [Fact]
    public void EvaluateTimezoneOnlyBonusWhenNoLanguageSignal()
    {
        var (score, triggers) = CreateWesternScorer().Evaluate(new ClientFingerprintData
        {
            ResolvedCountryCode = "NL",
            SystemTimezone = "Europe/Moscow",
        });

        // Timezone 25 + timezone-only bonus 15 = 40.
        Assert.Equal(40, score);
        Assert.Contains(FraudTrigger.InconsistencyIpTimezone, triggers);
    }

    [Fact]
    public void EvaluateLanguageOnlyBonusWhenNoTimezoneSignal()
    {
        var (score, triggers) = CreateWesternScorer().Evaluate(new ClientFingerprintData
        {
            ResolvedCountryCode = "NL",
            BrowserLanguages = ["ru-RU"],
        });

        // Browser language 15 + language-only bonus 5 = 20.
        Assert.Equal(20, score);
        Assert.Contains(FraudTrigger.InconsistencyIpLanguageOnly, triggers);
    }

    [Fact]
    public void EvaluateCapsTheScoreAtOneHundred()
    {
        var (score, _) = CreateWesternScorer().Evaluate(new ClientFingerprintData
        {
            ResolvedCountryCode = "RU",
            SystemTimezone = "Europe/Moscow",
            BrowserLanguages = ["ru-RU"],
            AcceptLanguage = "ru-RU",
            HasCyrillicFontSupport = true,
            HasArabicFontSupport = true,
            HasCjkFontSupport = true,
            HasDevanagariSupport = true,
        });

        Assert.Equal(100, score);
    }

    [Fact]
    public void EvaluateNeutralOptionsUsesExpectedCountries()
    {
        var scorer = new SuspicionScorer(new GeoCulturalConsistencyOptions
        {
            ExpectedCountries = ["NL"],
            InconsistentTimezones = ["Europe/Moscow"],
            InconsistentLanguageCodes = ["ru"],
        });

        var (score, triggers) = scorer.Evaluate(new ClientFingerprintData
        {
            ResolvedCountryCode = "NL",
            SystemTimezone = "Europe/Moscow",
            BrowserLanguages = ["ru-RU"],
        });

        Assert.Equal(70, score);
        Assert.Contains(FraudTrigger.InconsistencyIpLanguageAndTimezone, triggers);
    }
}
