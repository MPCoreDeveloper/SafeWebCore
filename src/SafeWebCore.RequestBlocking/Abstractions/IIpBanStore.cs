using System.Net;

namespace SafeWebCore.RequestBlocking.Abstractions;

/// <summary>
/// Stores temporary bans and the hit counters that feed the opt-in auto-ban.
/// </summary>
/// <remarks>
/// The default <c>InMemoryIpBanStore</c> keeps state per process. Implement this interface when bans must
/// be shared across instances (Redis, a database, an in-memory distributed cache) or when your WAF already
/// owns the ban list.
/// </remarks>
public interface IIpBanStore
{
    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="ipAddress"/> is currently banned.
    /// </summary>
    /// <param name="ipAddress">The client IP address to check.</param>
    /// <returns><see langword="true"/> when the address is banned.</returns>
    bool IsBanned(IPAddress ipAddress);

    /// <summary>
    /// Counts one suspicious request for <paramref name="ipAddress"/> and bans the address once
    /// <paramref name="threshold"/> hits fall inside <paramref name="window"/>.
    /// </summary>
    /// <param name="ipAddress">The client IP address.</param>
    /// <param name="threshold">Number of hits within the window that triggers a ban.</param>
    /// <param name="window">The sliding window in which hits are counted.</param>
    /// <param name="banDuration">How long the address stays banned.</param>
    /// <returns><see langword="true"/> when this call caused the address to be banned.</returns>
    bool RecordSuspiciousHit(IPAddress ipAddress, int threshold, TimeSpan window, TimeSpan banDuration);

    /// <summary>
    /// Bans <paramref name="ipAddress"/> for <paramref name="duration"/>.
    /// </summary>
    /// <param name="ipAddress">The client IP address to ban.</param>
    /// <param name="duration">The ban duration.</param>
    void Ban(IPAddress ipAddress, TimeSpan duration);

    /// <summary>
    /// Removes an existing ban and resets the hit counter for <paramref name="ipAddress"/>.
    /// </summary>
    /// <param name="ipAddress">The client IP address to release.</param>
    /// <returns><see langword="true"/> when an active ban was removed.</returns>
    bool Unban(IPAddress ipAddress);
}
