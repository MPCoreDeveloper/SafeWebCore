using System.Diagnostics.Metrics;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Opt-in metrics for request blocking using <see cref="System.Diagnostics.Metrics"/>.
/// </summary>
/// <remarks>
/// Instruments are created when <c>AddSafeWebCoreRequestBlocking</c> runs. Nothing is exported unless the
/// application configures an exporter (OpenTelemetry, Prometheus, a custom <see cref="MeterListener"/>).
/// </remarks>
public sealed class RequestBlockingMetrics
{
    /// <summary>The canonical meter name used for request-blocking metrics.</summary>
    public const string MeterName = "SafeWebCore.RequestBlocking";

    /// <summary>The underlying meter, for advanced scenarios.</summary>
    public Meter Meter { get; }

    /// <summary>Counter for blocked requests, tagged with <c>reason</c> and <c>country</c>.</summary>
    public Counter<long> BlockedRequests { get; }

    /// <summary>Counter for addresses that the auto-ban banned.</summary>
    public Counter<long> AutoBans { get; }

    /// <summary>Counter for blocked-request sink failures that were isolated.</summary>
    public Counter<long> SinkFailures { get; }

    /// <summary>
    /// Creates the request-blocking instruments.
    /// </summary>
    public RequestBlockingMetrics()
    {
        Meter = new Meter(MeterName, "1.0");

        BlockedRequests = Meter.CreateCounter<long>(
            "safewebcore.blocked_requests_total",
            unit: "{requests}",
            description: "Total number of requests rejected by the request-blocking middleware.");

        AutoBans = Meter.CreateCounter<long>(
            "safewebcore.auto_bans_total",
            unit: "{addresses}",
            description: "Total number of client addresses banned by the auto-ban.");

        SinkFailures = Meter.CreateCounter<long>(
            "safewebcore.blocked_request_sink_failures_total",
            unit: "{failures}",
            description: "Total number of blocked-request sink failures isolated so the blocked response stays unaffected.");
    }
}
