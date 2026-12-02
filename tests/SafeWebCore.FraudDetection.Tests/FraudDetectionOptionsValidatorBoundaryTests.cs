using SafeWebCore.FraudDetection.Infrastructure;

#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// The exact boundary rules of <see cref="FraudDetectionOptionsValidator"/> (zero allowed, equality allowed, null).
/// </summary>
public sealed class FraudDetectionOptionsValidatorBoundaryTests
{
    [Fact]
    public void ZeroThresholdsAreAllowed()
    {
        var options = FraudValidationTestSupport.CreateValid();
        options.WesternImpersonation.MediumSuspicionThreshold = 0;
        options.WesternImpersonation.HighSuspicionThreshold = 0;
        options.WesternImpersonation.FakeWesternThreshold = 0;

        Assert.True(FraudValidationTestSupport.Validate(options).Succeeded);
    }

    [Fact]
    public void MediumEqualToHighIsAllowed()
    {
        var options = FraudValidationTestSupport.CreateValid();
        options.WesternImpersonation.MediumSuspicionThreshold = 40;
        options.WesternImpersonation.HighSuspicionThreshold = 40;
        options.WesternImpersonation.FakeWesternThreshold = 85;

        Assert.True(FraudValidationTestSupport.Validate(options).Succeeded);
    }

    [Fact]
    public void HighEqualToFakeWesternIsAllowed()
    {
        var options = FraudValidationTestSupport.CreateValid();
        options.WesternImpersonation.MediumSuspicionThreshold = 30;
        options.WesternImpersonation.HighSuspicionThreshold = 70;
        options.WesternImpersonation.FakeWesternThreshold = 70;

        Assert.True(FraudValidationTestSupport.Validate(options).Succeeded);
    }

    [Fact]
    public void ValidateRejectsNullOptions()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new FraudDetectionOptionsValidator().Validate(null, null!);
        });
    }
}
