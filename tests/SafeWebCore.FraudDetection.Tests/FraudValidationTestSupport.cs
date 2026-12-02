using Microsoft.Extensions.Options;
using SafeWebCore.FraudDetection.Infrastructure;
using SafeWebCore.FraudDetection.Options;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>Shared helpers for the fraud-detection options validator tests.</summary>
internal static class FraudValidationTestSupport
{
    /// <summary>A configuration that passes every rule (e-mail notifications disarmed).</summary>
    internal static FraudDetectionOptions CreateValid() => new()
    {
        PenTestDetection = new PenTestDetectionOptions { SendAuthorizationCheckEmail = false },
    };

    internal static ValidateOptionsResult Validate(FraudDetectionOptions options)
        => new FraudDetectionOptionsValidator().Validate(null, options);

    internal static void AssertFailsContaining(ValidateOptionsResult result, string fragment)
    {
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains(fragment, StringComparison.Ordinal));
    }
}
