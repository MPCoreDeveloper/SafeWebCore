namespace SafeWebCore.RequestBlocking.Models;

/// <summary>
/// Reason why a request was rejected by <c>RequestBlockingMiddleware</c>.
/// </summary>
public enum BlockReason
{
    /// <summary>The request was not blocked.</summary>
    None = 0,

    /// <summary>The client IP address matched <c>BlockedIpAddresses</c>.</summary>
    IpAddress = 1,

    /// <summary>The client IP address matched one of the <c>BlockedIpRanges</c> CIDR ranges.</summary>
    IpRange = 2,

    /// <summary>The resolved country of the client is blocked, or is missing from the configured allow-list.</summary>
    Country = 3,

    /// <summary>The <c>User-Agent</c> header contains one of the <c>BlockedUserAgentTokens</c>.</summary>
    UserAgent = 4,

    /// <summary>The request path matched one of the <c>BlockedPathPatterns</c>.</summary>
    Path = 5,

    /// <summary>The client IP address was banned by the auto-ban tracker after repeated suspicious requests.</summary>
    AutoBan = 6
}
