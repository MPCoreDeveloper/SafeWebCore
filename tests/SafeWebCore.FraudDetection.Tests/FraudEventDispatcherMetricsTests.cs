using System.Diagnostics.Metrics;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Infrastructure;
using SafeWebCore.FraudDetection.Models;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Tests the dispatcher's own metric increments and its null handling.
/// </summary>
public sealed class FraudEventDispatcherMetricsTests
{
    [Fact]
    public void DispatchIncrementsAllThreeCountersWithTags()
    {
        var metrics = new SafeWebCoreFraudMetrics();
        long analyses = 0;
        long risk = 0;
        long verdict = 0;
        Dictionary<string, object?>? riskTags = null;
        Dictionary<string, object?>? verdictTags = null;

        using var listener = new MeterListener();
        listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, state) =>
        {
            if (ReferenceEquals(instrument, metrics.FraudAnalyses))
            {
                analyses += measurement;
            }
            else if (ReferenceEquals(instrument, metrics.FraudEventsByRisk))
            {
                risk += measurement;
                riskTags = ToDictionary(tags);
            }
            else if (ReferenceEquals(instrument, metrics.FraudEventsByVerdict))
            {
                verdict += measurement;
                verdictTags = ToDictionary(tags);
            }
        });
        listener.EnableMeasurementEvents(metrics.FraudAnalyses);
        listener.EnableMeasurementEvents(metrics.FraudEventsByRisk);
        listener.EnableMeasurementEvents(metrics.FraudEventsByVerdict);
        listener.Start();

        var report = new FraudReport
        {
            Verdict = FraudVerdict.HighlySuspicious,
            Risk = RiskScore.FromScoreAndVerdict(70, FraudVerdict.HighlySuspicious),
        };

        new FraudEventDispatcher([], metrics).Dispatch(new FraudEvent { Report = report });

        Assert.Equal(1, analyses);
        Assert.Equal(1, risk);
        Assert.Equal(RiskLevel.High.ToString(), riskTags!["risk_level"]?.ToString());
        Assert.Equal(1, verdict);
        Assert.Equal(FraudVerdict.HighlySuspicious.ToString(), verdictTags!["verdict"]?.ToString());
    }

    [Fact]
    public void DispatchWithNullSinksDoesNotThrow()
    {
        var dispatcher = new FraudEventDispatcher(null!);

        var exception = Record.Exception(() => dispatcher.Dispatch(new FraudEvent { Report = new FraudReport() }));

        Assert.Null(exception);
    }

    [Fact]
    public void DispatchWithNullEventDoesNotThrow()
    {
        var dispatcher = new FraudEventDispatcher([], new SafeWebCoreFraudMetrics());

        var exception = Record.Exception(() => dispatcher.Dispatch(null!));

        Assert.Null(exception);
    }

    private static Dictionary<string, object?> ToDictionary(ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        var dictionary = new Dictionary<string, object?>();
        foreach (var tag in tags)
            dictionary[tag.Key] = tag.Value;

        return dictionary;
    }
}
