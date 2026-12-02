using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Tests for the travel-mode score adjustment the detectors apply.
/// </summary>
public sealed class TravelModeEvaluatorTests
{
    private static GeoCulturalConsistencyOptions Options(bool enableTravelMode = true) => new()
    {
        KnownTravelCountries = ["TR"],
        TravelTimezones = ["Europe/Istanbul"],
        InconsistentLanguageCodes = ["ru"],
        EnableTravelMode = enableTravelMode,
    };

    [Fact]
    public void ReturnsRawScoreWhenTravelModeIsDisabled()
    {
        var evaluator = new TravelModeEvaluator(Options(enableTravelMode: false));
        var data = new ClientFingerprintData { ResolvedCountryCode = "TR", BrowserLanguages = ["nl-NL"] };

        Assert.Equal(100, evaluator.AdjustScore(100, data));
    }

    [Fact]
    public void ReturnsZeroWhenTheRawScoreIsZero()
    {
        var evaluator = new TravelModeEvaluator(Options());
        var data = new ClientFingerprintData { ResolvedCountryCode = "TR", BrowserLanguages = ["nl-NL"] };

        Assert.Equal(0, evaluator.AdjustScore(0, data));
    }

    [Fact]
    public void ReducesForATravelCountryWithAnExpectedLanguage()
    {
        var evaluator = new TravelModeEvaluator(Options());
        var data = new ClientFingerprintData { ResolvedCountryCode = "TR", BrowserLanguages = ["nl-NL"] };

        Assert.Equal(55, evaluator.AdjustScore(100, data));
    }

    [Fact]
    public void ReducesForATravelTimezoneWithAnExpectedLanguage()
    {
        var evaluator = new TravelModeEvaluator(Options());
        var data = new ClientFingerprintData { SystemTimezone = "Europe/Istanbul", AcceptLanguage = "nl-NL,nl;q=0.9" };

        Assert.Equal(55, evaluator.AdjustScore(100, data));
    }

    [Fact]
    public void DoesNotReduceWhenTheLanguageIsInconsistent()
    {
        var evaluator = new TravelModeEvaluator(Options());
        var data = new ClientFingerprintData { ResolvedCountryCode = "TR", BrowserLanguages = ["ru-RU"] };

        Assert.Equal(100, evaluator.AdjustScore(100, data));
    }

    [Fact]
    public void DoesNotReduceWhenNoLanguageIsReported()
    {
        var evaluator = new TravelModeEvaluator(Options());
        var data = new ClientFingerprintData { ResolvedCountryCode = "TR" };

        Assert.Equal(100, evaluator.AdjustScore(100, data));
    }

    [Fact]
    public void DoesNotReduceWhenNotATravelDestination()
    {
        var evaluator = new TravelModeEvaluator(Options());
        var data = new ClientFingerprintData { ResolvedCountryCode = "US", BrowserLanguages = ["nl-NL"] };

        Assert.Equal(100, evaluator.AdjustScore(100, data));
    }
}
