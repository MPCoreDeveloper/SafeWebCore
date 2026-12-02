using SafeWebCore.FraudDetection.Models;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Tests for the additive <see cref="RiskScore"/> derivation.
/// </summary>
public sealed class RiskScoreTests
{
    [Theory]
    [InlineData(FraudVerdict.Clean, RiskLevel.Low)]
    [InlineData(FraudVerdict.Suspicious, RiskLevel.Medium)]
    [InlineData(FraudVerdict.HighlySuspicious, RiskLevel.High)]
    [InlineData(FraudVerdict.RegionImpersonation, RiskLevel.Critical)]
    public void FromScoreAndVerdictMapsEachVerdict(FraudVerdict verdict, RiskLevel expected)
    {
        Assert.Equal(expected, RiskScore.FromScoreAndVerdict(50, verdict).Level);
    }

    [Fact]
    public void FromScoreAndVerdictFailsClosedForAnUnknownVerdict()
    {
        Assert.Equal(RiskLevel.Unclassified, RiskScore.FromScoreAndVerdict(50, (FraudVerdict)999).Level);
    }

    [Fact]
    public void FromScoreAndVerdictClampsTheScore()
    {
        Assert.Equal(0, RiskScore.FromScoreAndVerdict(-5, FraudVerdict.Clean).Score);
        Assert.Equal(100, RiskScore.FromScoreAndVerdict(150, FraudVerdict.RegionImpersonation).Score);
    }

    [Fact]
    public void FromScoreAndVerdictDropsBlankSummaries()
    {
        Assert.Null(RiskScore.FromScoreAndVerdict(10, FraudVerdict.Clean, null).Summary);
        Assert.Null(RiskScore.FromScoreAndVerdict(10, FraudVerdict.Clean, string.Empty).Summary);
        Assert.Null(RiskScore.FromScoreAndVerdict(10, FraudVerdict.Clean, "   ").Summary);
    }

    [Fact]
    public void FromScoreAndVerdictKeepsANonBlankSummary()
    {
        Assert.Equal("High inconsistency", RiskScore.FromScoreAndVerdict(10, FraudVerdict.Suspicious, "High inconsistency").Summary);
    }
}
