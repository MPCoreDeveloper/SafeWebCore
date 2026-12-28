using SafeWebCore.RequestBlocking.Models;

namespace SafeWebCore.RequestBlocking.Abstractions;

/// <summary>
/// Receives a <see cref="BlockedRequestEvent"/> for every request the blocking middleware rejects.
/// </summary>
/// <remarks>
/// Register one or more implementations with
/// <c>AddBlockedRequestSink&lt;TSink&gt;()</c>. A default logging sink is registered automatically.
/// A sink that throws is isolated: the failure is counted and the remaining sinks still run, so the
/// blocked response is never affected by a broken sink.
/// </remarks>
public interface IBlockedRequestSink
{
    /// <summary>
    /// Called once for every blocked request.
    /// </summary>
    /// <param name="blockedRequest">The blocked-request details.</param>
    void OnBlockedRequest(BlockedRequestEvent blockedRequest);
}
