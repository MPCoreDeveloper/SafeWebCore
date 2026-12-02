using SafeWebCore.FraudDetection.Infrastructure;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Pins the meter, instrument names, units and descriptions of the fraud metrics so a rename is caught.
/// </summary>
public sealed class SafeWebCoreFraudMetricsMetadataTests
{
    [Fact]
    public void MeterMetadataIsStable()
    {
        var metrics = new SafeWebCoreFraudMetrics();

        Assert.Equal("SafeWebCore.FraudDetection", metrics.Meter.Name);
        Assert.Equal("1.0", metrics.Meter.Version);
    }

    [Fact]
    public void FraudAnalysesInstrumentIsStable()
    {
        var metrics = new SafeWebCoreFraudMetrics();

        Assert.Equal("safewebcore.fraud_analyses_total", metrics.FraudAnalyses.Name);
        Assert.Equal("{analyses}", metrics.FraudAnalyses.Unit);
        Assert.Equal("Total number of fraud analyses performed.", metrics.FraudAnalyses.Description);
    }

    [Fact]
    public void FraudEventsByRiskInstrumentIsStable()
    {
        var metrics = new SafeWebCoreFraudMetrics();

        Assert.Equal("safewebcore.fraud_events_by_risk_total", metrics.FraudEventsByRisk.Name);
        Assert.Equal("{events}", metrics.FraudEventsByRisk.Unit);
        Assert.StartsWith("Fraud events broken down by RiskLevel", metrics.FraudEventsByRisk.Description);
    }

    [Fact]
    public void FraudEventsByVerdictInstrumentIsStable()
    {
        var metrics = new SafeWebCoreFraudMetrics();

        Assert.Equal("safewebcore.fraud_events_by_verdict_total", metrics.FraudEventsByVerdict.Name);
        Assert.Equal("{events}", metrics.FraudEventsByVerdict.Unit);
        Assert.StartsWith("Fraud events broken down by FraudVerdict", metrics.FraudEventsByVerdict.Description);
    }

    [Fact]
    public void FraudEventSinkFailuresInstrumentIsStable()
    {
        var metrics = new SafeWebCoreFraudMetrics();

        Assert.Equal("safewebcore.fraud_event_sink_failures_total", metrics.FraudEventSinkFailures.Name);
        Assert.Equal("{failures}", metrics.FraudEventSinkFailures.Unit);
        Assert.StartsWith("Total number of fraud event sink failures", metrics.FraudEventSinkFailures.Description);
    }
}
