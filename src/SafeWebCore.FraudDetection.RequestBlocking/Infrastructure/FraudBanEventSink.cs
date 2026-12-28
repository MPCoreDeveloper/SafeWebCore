using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.RequestBlocking.Options;
using SafeWebCore.RequestBlocking.Abstractions;

namespace SafeWebCore.FraudDetection.RequestBlocking.Infrastructure;

/// <summary>
/// Turns a <see cref="FraudEvent"/> into an actual address ban in the <see cref="IIpBanStore"/> used by
/// <c>SafeWebCore.RequestBlocking</c>.
/// </summary>
/// <remarks>
/// <para>
/// Registered by <c>AddFraudBanBridge()</c> as an <see cref="IFraudEventSink"/>, so it observes every fraud
/// analysis without changing the detector. When a trigger in <see cref="FraudBanBridgeOptions"/> fires, the client
/// address is banned; the blocking middleware then rejects the next request with one lookup instead of another
/// analysis.
/// </para>
/// <para>
/// The address comes from <see cref="FraudEvent.Fingerprint"/> when the event carries it (the default detectors do
/// not, for privacy), otherwise from the current HTTP request via <see cref="IHttpContextAccessor"/>. Behind a proxy,
/// call <c>UseForwardedHeaders()</c> first so the request carries the real client address.
/// </para>
/// </remarks>
public sealed partial class FraudBanEventSink : IFraudEventSink
{
    private readonly IIpBanStore _banStore;
    private readonly IOptionsMonitor<FraudBanBridgeOptions> _options;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<FraudBanEventSink> _logger;

    /// <summary>
    /// Creates the sink.
    /// </summary>
    /// <param name="banStore">The ban store that the blocking middleware also consults.</param>
    /// <param name="options">The bridge options, observed so configuration reloads apply.</param>
    /// <param name="httpContextAccessor">Accessor for the current request, used when the event carries no fingerprint.</param>
    /// <param name="logger">The logger for ban and skip messages.</param>
    public FraudBanEventSink(
        IIpBanStore banStore,
        IOptionsMonitor<FraudBanBridgeOptions> options,
        IHttpContextAccessor httpContextAccessor,
        ILogger<FraudBanEventSink> logger)
    {
        ArgumentNullException.ThrowIfNull(banStore);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(httpContextAccessor);
        ArgumentNullException.ThrowIfNull(logger);

        _banStore = banStore;
        _options = options;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    /// <inheritdoc />
    public void OnFraudEvent(FraudEvent fraudEvent)
    {
        ArgumentNullException.ThrowIfNull(fraudEvent);

        var options = _options.CurrentValue;
        if (!options.Enabled)
        {
            return;
        }

        var report = fraudEvent.Report;
        if (options.SkipAuthorizedPenTests && (report.IsAuthorizedPenTest || report.IsDetectionBypassed))
        {
            return;
        }

        var reason = ResolveBanReason(report, options);
        if (reason is null)
        {
            return;
        }

        if (!TryResolveClientAddress(fraudEvent, _httpContextAccessor, out var address))
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                LogMissingAddress(_logger, reason);
            }

            return;
        }

        _banStore.Ban(address, options.BanDuration);

        if (_logger.IsEnabled(LogLevel.Warning))
        {
            var ip = address.ToString();
            var banMinutes = ((int)Math.Ceiling(options.BanDuration.TotalMinutes)).ToString(CultureInfo.InvariantCulture);
            var risk = report.Risk.Level.ToString();

            LogFraudBan(_logger, ip, reason, report.SuspicionScore, risk, banMinutes);
        }
    }

    /// <summary>
    /// Decides whether the report triggers a ban and returns the reason, or <see langword="null"/>.
    /// </summary>
    /// <param name="report">The fraud report.</param>
    /// <param name="options">The bridge options.</param>
    /// <returns>A short reason label, or <see langword="null"/>.</returns>
    internal static string? ResolveBanReason(FraudReport report, FraudBanBridgeOptions options)
    {
        if (options.BanOnBlockRequest && report.RecommendedAction == RecommendedAction.BlockRequest)
        {
            return "BlockRequest";
        }

        if (options.MinimumRiskLevel is { } minimumRisk && report.Risk.Level >= minimumRisk)
        {
            return "Risk=" + report.Risk.Level;
        }

        if (options.BanDetectedScanners && report.IsPenTestScannerDetected)
        {
            return "Scanner";
        }

        if (options.MinimumSuspicionScore > 0 && report.SuspicionScore >= options.MinimumSuspicionScore)
        {
            return "Score=" + report.SuspicionScore.ToString(CultureInfo.InvariantCulture);
        }

        return null;
    }

    /// <summary>
    /// Resolves the address to ban: the event fingerprint first, then the current request.
    /// </summary>
    /// <param name="fraudEvent">The fraud event.</param>
    /// <param name="httpContextAccessor">The request accessor.</param>
    /// <param name="address">The resolved, normalized address.</param>
    /// <returns><see langword="true"/> when an address was found.</returns>
    internal static bool TryResolveClientAddress(
        FraudEvent fraudEvent,
        IHttpContextAccessor httpContextAccessor,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IPAddress? address)
    {
        var raw = fraudEvent.Fingerprint?.IpAddress;
        if (!string.IsNullOrWhiteSpace(raw) && IPAddress.TryParse(raw.Trim(), out var fromFingerprint))
        {
            address = Normalize(fromFingerprint);
            return true;
        }

        var remote = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;
        if (remote is not null)
        {
            address = Normalize(remote);
            return true;
        }

        address = null;
        return false;
    }

    private static IPAddress Normalize(IPAddress address)
        => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    [LoggerMessage(
        EventId = 4001,
        Level = LogLevel.Warning,
        Message = "FraudBan IpAddress={IpAddress} Reason={Reason} Score={Score} Risk={RiskLevel} BanMinutes={BanMinutes}")]
    private static partial void LogFraudBan(
        ILogger logger,
        string ipAddress,
        string reason,
        int score,
        string riskLevel,
        string banMinutes);

    [LoggerMessage(
        EventId = 4002,
        Level = LogLevel.Debug,
        Message = "FraudBan skipped for reason {Reason}: no client IP address is available (no fingerprint and no HTTP request).")]
    private static partial void LogMissingAddress(ILogger logger, string reason);
}
