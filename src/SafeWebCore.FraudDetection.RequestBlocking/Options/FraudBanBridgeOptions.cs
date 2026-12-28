using SafeWebCore.FraudDetection.Models;

namespace SafeWebCore.FraudDetection.RequestBlocking.Options;

/// <summary>
/// Configuration for the fraud-to-ban bridge: which fraud results ban the client address, and for how long.
/// </summary>
/// <remarks>
/// <para>
/// Every trigger is independent; the first one that fires decides the logged reason. With the defaults a
/// <see cref="RecommendedAction.BlockRequest"/> verdict or a detected scanner bans the address for one hour.
/// </para>
/// <para>
/// A <see cref="RiskLevel.Critical"/> verdict and a scanner signal are both "hard" signals, but this bridge is
/// still an application-level reaction: use it as defence in depth, not as a replacement for an edge WAF.
/// </para>
/// </remarks>
public sealed class FraudBanBridgeOptions
{
    /// <summary>
    /// Configuration section path used by default when binding from
    /// <see cref="Microsoft.Extensions.Configuration.IConfiguration"/>.
    /// </summary>
    public const string DefaultSectionName = "SafeWebCore:FraudDetection:RequestBlocking";

    /// <summary>
    /// Enables the bridge. Default: <see langword="true"/>; set it to <see langword="false"/> to keep the
    /// registration and disable every ban.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// How long a banned address stays banned. Default: one hour.
    /// </summary>
    public TimeSpan BanDuration { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Bans the address when the detector recommends <see cref="RecommendedAction.BlockRequest"/>.
    /// Default: <see langword="true"/>.
    /// </summary>
    public bool BanOnBlockRequest { get; set; } = true;

    /// <summary>
    /// Also bans when <see cref="FraudReport.Risk"/> reaches this level or higher. Default:
    /// <see langword="null"/> (off). <see cref="RiskLevel.Unclassified"/> counts as the highest level, so an
    /// unrecognized verdict never silently passes the threshold.
    /// </summary>
    public RiskLevel? MinimumRiskLevel { get; set; }

    /// <summary>
    /// Bans the address when the pen-test/scanner heuristics fired
    /// (<see cref="FraudReport.IsPenTestScannerDetected"/>). Default: <see langword="true"/>.
    /// </summary>
    public bool BanDetectedScanners { get; set; } = true;

    /// <summary>
    /// Also bans when <see cref="FraudReport.SuspicionScore"/> reaches this score. Default: <c>0</c> (off).
    /// </summary>
    public int MinimumSuspicionScore { get; set; }

    /// <summary>
    /// Never bans an authorized penetration test (<see cref="FraudReport.IsAuthorizedPenTest"/>) or a request
    /// whose detection was bypassed (<see cref="FraudReport.IsDetectionBypassed"/>). Default: <see langword="true"/>.
    /// </summary>
    public bool SkipAuthorizedPenTests { get; set; } = true;
}
