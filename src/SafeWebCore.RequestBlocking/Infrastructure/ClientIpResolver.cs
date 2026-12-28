using System.Net;
using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Resolves the address a blocking decision is based on.
/// </summary>
/// <remarks>
/// A forwarding header is only read when the immediate remote address is one of the configured
/// <see cref="RequestBlockingOptions.TrustedProxyIpRanges"/>. Without that check any client could pick
/// its own "IP address" and bypass every IP and country rule.
/// </remarks>
internal static class ClientIpResolver
{
    /// <summary>
    /// Resolves the client IP address from the connection, or from the configured client-IP header when the
    /// request arrives from a trusted proxy.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <param name="options">The blocking options.</param>
    /// <param name="trustedProxies">The parsed trusted proxy ranges.</param>
    /// <returns>The client IP address, or <see langword="null"/> when it cannot be determined.</returns>
    public static IPAddress? Resolve(HttpContext context, RequestBlockingOptions options, IpRuleSet trustedProxies)
    {
        var remoteAddress = context.Connection.RemoteIpAddress;
        if (remoteAddress is null)
        {
            return null;
        }

        if (string.IsNullOrEmpty(options.ClientIpHeaderName) || !trustedProxies.Contains(remoteAddress))
        {
            return IpRuleSet.Normalize(remoteAddress);
        }

        var headerValue = context.Request.Headers[options.ClientIpHeaderName].ToString();
        if (headerValue.Length == 0)
        {
            return IpRuleSet.Normalize(remoteAddress);
        }

        // X-Forwarded-For is a comma-separated list; the left-most entry is the original client.
        var comma = headerValue.IndexOf(',', StringComparison.Ordinal);
        var candidate = (comma >= 0 ? headerValue[..comma] : headerValue).Trim();

        return IPAddress.TryParse(candidate, out var parsed)
            ? IpRuleSet.Normalize(parsed)
            : IpRuleSet.Normalize(remoteAddress);
    }
}
