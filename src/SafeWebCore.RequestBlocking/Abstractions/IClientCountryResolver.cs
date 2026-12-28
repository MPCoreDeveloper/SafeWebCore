using System.Net;

namespace SafeWebCore.RequestBlocking.Abstractions;

/// <summary>
/// Resolves the country of a client IP address for country-based blocking rules.
/// </summary>
/// <remarks>
/// <para>
/// Implement this interface with your own geo-IP provider (MaxMind GeoIP2, IP2Location, an internal
/// API, ...) and register it with <c>AddSafeWebCoreRequestBlockingCountryResolver&lt;TResolver&gt;()</c>.
/// </para>
/// <para>
/// When your edge (Cloudflare, Azure Front Door, a reverse proxy) already sets a country header, set
/// <c>RequestBlockingOptions.CountryHeaderName</c> instead and leave this resolver unregistered. Such a
/// header is only trusted when the request arrives from one of the configured
/// <c>RequestBlockingOptions.TrustedProxyIpRanges</c>, so a client cannot spoof it.
/// </para>
/// </remarks>
public interface IClientCountryResolver
{
    /// <summary>
    /// Returns the ISO 3166-1 alpha-2 country code for <paramref name="ipAddress"/>,
    /// or <see langword="null"/> when the country is unknown.
    /// </summary>
    /// <param name="ipAddress">The client IP address.</param>
    /// <returns>A two-letter country code such as <c>NL</c>, or <see langword="null"/>.</returns>
    string? GetCountryCode(IPAddress ipAddress);
}
