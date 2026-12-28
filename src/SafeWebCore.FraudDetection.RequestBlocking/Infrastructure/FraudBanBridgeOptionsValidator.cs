using Microsoft.Extensions.Options;
using SafeWebCore.FraudDetection.RequestBlocking.Options;

namespace SafeWebCore.FraudDetection.RequestBlocking.Infrastructure;

/// <summary>
/// Validates <see cref="FraudBanBridgeOptions"/> at startup: a bridge that can never ban, or bans for a nonsensical
/// duration, is a configuration error and not a runtime surprise.
/// </summary>
public sealed class FraudBanBridgeOptionsValidator : IValidateOptions<FraudBanBridgeOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, FraudBanBridgeOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();

        if (options.BanDuration <= TimeSpan.Zero)
        {
            failures.Add(
                "BanDuration must be positive. " +
                "Fix: use a duration such as 01:00:00.");
        }

        if (options.MinimumSuspicionScore is < 0 or > 100)
        {
            failures.Add(
                $"MinimumSuspicionScore {options.MinimumSuspicionScore} is outside 0-100. " +
                "Fix: use a score between 0 (off) and 100.");
        }

        if (!options.BanOnBlockRequest
            && options.MinimumRiskLevel is null
            && !options.BanDetectedScanners
            && options.MinimumSuspicionScore == 0)
        {
            failures.Add(
                "The fraud ban bridge is enabled but every trigger is off, so no address can ever be banned. " +
                "Fix: enable BanOnBlockRequest, BanDetectedScanners, MinimumRiskLevel or MinimumSuspicionScore; " +
                "or set Enabled = false.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
