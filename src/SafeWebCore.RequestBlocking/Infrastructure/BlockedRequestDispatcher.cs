using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Models;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Delivers a <see cref="BlockedRequestEvent"/> to every registered sink, isolating failures.
/// </summary>
/// <remarks>
/// Every sink runs inside its own <c>try</c>, so one broken sink cannot skip the sinks registered after it
/// and cannot break the blocked response. A swallowed failure is counted in
/// <see cref="RequestBlockingMetrics.SinkFailures"/>.
/// </remarks>
public sealed class BlockedRequestDispatcher
{
    private readonly IBlockedRequestSink[] _sinks;
    private readonly RequestBlockingMetrics _metrics;

    /// <summary>
    /// Creates a dispatcher for the provided sinks.
    /// </summary>
    /// <param name="sinks">The sinks that receive blocked requests.</param>
    /// <param name="metrics">The metrics that count isolated failures.</param>
    public BlockedRequestDispatcher(IEnumerable<IBlockedRequestSink> sinks, RequestBlockingMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);

        _sinks = sinks?.ToArray() ?? [];
        _metrics = metrics;
    }

    /// <summary>
    /// Dispatches one blocked request to all sinks.
    /// </summary>
    /// <param name="blockedRequest">The blocked-request details.</param>
    public void Dispatch(BlockedRequestEvent blockedRequest)
    {
        foreach (var sink in _sinks)
        {
            try
            {
                sink.OnBlockedRequest(blockedRequest);
            }
            catch
            {
                // Observability must never break the response. Isolate the sink and count the failure.
                _metrics.SinkFailures.Add(1);
            }
        }
    }
}
