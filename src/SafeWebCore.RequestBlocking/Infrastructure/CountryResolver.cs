using System.Net;
using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Resolves the country code from a trusted edge header, or falls back to the registered
/// <see cref="IClientCountryResolver"/>.
/// </summary>
internal static class CountryResolver
{
    /// <summary>
    /// Resolves the ISO 3166-1 alpha-2 country code for the current request.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <param name="options">The blocking options.</param>
    /// <param name="trustedProxies">The parsed trusted proxy ranges.</param>
    /// <param name="resolver">The registered country resolver.</param>
    /// <param name="clientIp">The resolved client IP address.</param>
    /// <returns>An upper-case two-letter country code, or <see langword="null"/> when unknown.</returns>
    public static string? Resolve(
        HttpContext context,
        RequestBlockingOptions options,
        IpRuleSet trustedProxies,
        IClientCountryResolver resolver,
        IPAddress? clientIp)
    {
        var headerCountry = ResolveFromHeader(context, options, trustedProxies);
        if (headerCountry is not null)
        {
            return headerCountry;
        }

        return clientIp is null ? null : Normalize(resolver.GetCountryCode(clientIp));
    }

    /// <summary>
    /// Normalizes a country code to upper case, or returns <see langword="null"/> when it is not a
    /// two-letter code.
    /// </summary>
    /// <param name="countryCode">The raw country code.</param>
    /// <returns>The normalized code, or <see langword="null"/>.</returns>
    public static string? Normalize(string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return null;
        }

        var trimmed = countryCode.Trim();
        return trimmed.Length == 2 && char.IsAsciiLetter(trimmed[0]) && char.IsAsciiLetter(trimmed[1])
            ? trimmed.ToUpperInvariant()
            : null;
    }

    private static string? ResolveFromHeader(
        HttpContext context,
        RequestBlockingOptions options,
        IpRuleSet trustedProxies)
    {
        if (string.IsNullOrEmpty(options.CountryHeaderName))
        {
            return null;
        }

        var remoteAddress = context.Connection.RemoteIpAddress;
        if (remoteAddress is null || !trustedProxies.Contains(remoteAddress))
        {
            return null;
        }

        return Normalize(context.Request.Headers[options.CountryHeaderName].ToString());
    }
}
