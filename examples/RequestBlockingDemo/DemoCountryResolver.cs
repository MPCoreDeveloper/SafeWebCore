using System.Net;
using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Abstractions;

namespace RequestBlockingDemo;

/// <summary>
/// Demo-only country resolver: reads the <c>X-Demo-Country</c> header and falls back to <c>NL</c>.
/// </summary>
/// <remarks>
/// This exists so the demo shows country blocking without a geo-IP database or an edge provider.
/// <b>Do not copy this into production:</b> a client can set any header. In a real application the country comes
/// from a trusted edge header (configured with <c>UseCountryHeader</c> and <c>TrustedProxyIpRanges</c>) or from
/// your own geo-IP lookup behind <see cref="IClientCountryResolver"/>.
/// </remarks>
public sealed class DemoCountryResolver(IHttpContextAccessor httpContextAccessor) : IClientCountryResolver
{
    /// <summary>The header the demo uses to pretend the client is in another country.</summary>
    public const string CountryHeaderName = "X-Demo-Country";

    /// <inheritdoc />
    public string? GetCountryCode(IPAddress ipAddress)
    {
        var demoValue = httpContextAccessor.HttpContext?.Request.Headers[CountryHeaderName].ToString();

        return string.IsNullOrWhiteSpace(demoValue)
            ? "NL"
            : demoValue.Trim().ToUpperInvariant();
    }
}
