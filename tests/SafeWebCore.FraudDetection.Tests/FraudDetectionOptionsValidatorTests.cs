#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Tests for the western-threshold rules of <see cref="Infrastructure.FraudDetectionOptionsValidator"/>.
/// </summary>
public sealed class FraudDetectionOptionsValidatorTests
{
    [Fact]
    public void ValidOptionsSucceed()
    {
        Assert.True(FraudValidationTestSupport.Validate(FraudValidationTestSupport.CreateValid()).Succeeded);
    }

    [Fact]
    public void NegativeMediumThresholdFails()
    {
        var options = FraudValidationTestSupport.CreateValid();
        options.WesternImpersonation.MediumSuspicionThreshold = -1;

        FraudValidationTestSupport.AssertFailsContaining(
            FraudValidationTestSupport.Validate(options), "greater than or equal to zero");
    }

    [Fact]
    public void NegativeHighThresholdFails()
    {
        var options = FraudValidationTestSupport.CreateValid();
        options.WesternImpersonation.HighSuspicionThreshold = -1;

        FraudValidationTestSupport.AssertFailsContaining(
            FraudValidationTestSupport.Validate(options), "greater than or equal to zero");
    }

    [Fact]
    public void NegativeFakeWesternThresholdFails()
    {
        var options = FraudValidationTestSupport.CreateValid();
        options.WesternImpersonation.FakeWesternThreshold = -1;

        FraudValidationTestSupport.AssertFailsContaining(
            FraudValidationTestSupport.Validate(options), "greater than or equal to zero");
    }

    [Fact]
    public void MediumGreaterThanHighFails()
    {
        var options = FraudValidationTestSupport.CreateValid();
        options.WesternImpersonation.MediumSuspicionThreshold = 70;

        FraudValidationTestSupport.AssertFailsContaining(
            FraudValidationTestSupport.Validate(options),
            "MediumSuspicionThreshold must be less than or equal to HighSuspicionThreshold");
    }

    [Fact]
    public void HighGreaterThanFakeWesternFails()
    {
        var options = FraudValidationTestSupport.CreateValid();
        options.WesternImpersonation.HighSuspicionThreshold = 90;

        FraudValidationTestSupport.AssertFailsContaining(
            FraudValidationTestSupport.Validate(options),
            "HighSuspicionThreshold must be less than or equal to FakeWesternThreshold");
    }
}
