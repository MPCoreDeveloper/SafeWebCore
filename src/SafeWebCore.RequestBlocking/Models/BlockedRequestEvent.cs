namespace SafeWebCore.RequestBlocking.Models;

/// <summary>
/// Describes a request that <c>RequestBlockingMiddleware</c> rejected, so a consumer can log it,
/// send it to a SIEM, raise an alert or feed it into its own ban store.
/// </summary>
/// <remarks>
/// Instances are created by the middleware and handed to every registered
/// <see cref="Abstractions.IBlockedRequestSink"/>. The event intentionally carries only request
/// metadata: no request body, query string or headers beyond the user agent.
/// </remarks>
public sealed class BlockedRequestEvent
{
    /// <summary>Why the request was blocked.</summary>
    public BlockReason Reason { get; init; }

    /// <summary>The client IP address the decision was based on, or <see langword="null"/> when it could not be resolved.</summary>
    public string? IpAddress { get; init; }

    /// <summary>The request path that was blocked.</summary>
    public string Path { get; init; } = string.Empty;

    /// <summary>The HTTP method of the blocked request.</summary>
    public string Method { get; init; } = string.Empty;

    /// <summary>The resolved ISO 3166-1 alpha-2 country code, when a country rule was evaluated.</summary>
    public string? CountryCode { get; init; }

    /// <summary>The <c>User-Agent</c> header value of the blocked request.</summary>
    public string? UserAgent { get; init; }

    /// <summary>
    /// Whether the blocked request looked like a browser page navigation (and therefore received the optional
    /// HTML page) rather than an API call or a script.
    /// </summary>
    public bool IsBrowserRequest { get; init; }

    /// <summary>When the request was blocked (UTC).</summary>
    public DateTimeOffset Timestamp { get; init; }
}
