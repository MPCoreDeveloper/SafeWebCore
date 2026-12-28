using System.Net;
using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Validates <see cref="RequestBlockingOptions"/> at startup, so a typo in a CIDR range, country code or
/// status code fails fast instead of silently letting attacker traffic through — or locking visitors out.
/// </summary>
/// <remarks>
/// Registered automatically by <c>AddSafeWebCoreRequestBlocking</c> and executed through
/// <c>ValidateOnStart()</c>. Every failure message states the cause and a suggested fix.
/// </remarks>
public sealed class RequestBlockingOptionsValidator : IValidateOptions<RequestBlockingOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, RequestBlockingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        ValidateIpAddresses(options.AllowedIpAddresses, nameof(options.AllowedIpAddresses), failures);
        ValidateIpAddresses(options.BlockedIpAddresses, nameof(options.BlockedIpAddresses), failures);
        ValidateCidrRanges(options.AllowedIpRanges, nameof(options.AllowedIpRanges), failures);
        ValidateCidrRanges(options.BlockedIpRanges, nameof(options.BlockedIpRanges), failures);
        ValidateCidrRanges(options.TrustedProxyIpRanges, nameof(options.TrustedProxyIpRanges), failures);
        ValidateCountries(options.AllowedCountries, nameof(options.AllowedCountries), failures);
        ValidateCountries(options.BlockedCountries, nameof(options.BlockedCountries), failures);
        ValidateCountryOverlap(options, failures);
        ValidateTokens(options.BlockedUserAgentTokens, nameof(options.BlockedUserAgentTokens), failures);
        ValidateTokens(options.BlockedPathPatterns, nameof(options.BlockedPathPatterns), failures);
        ValidateExcludedPaths(options.ExcludedPaths, failures);

        if (options.StatusCode is < 400 or > 599)
        {
            failures.Add(
                $"StatusCode {options.StatusCode} is not a blocking status code. " +
                "Fix: use a 4xx or 5xx value such as 403 (default) or 404.");
        }

        ValidateHeaderTrust(options, failures);
        ValidateBlockPage(options, failures);
        ValidateAutoBan(options.AutoBan, failures);

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static void ValidateIpAddresses(IEnumerable<string>? values, string propertyName, List<string> failures)
    {
        if (values is null)
        {
            return;
        }

        foreach (var value in values.Where(value => !IPAddress.TryParse(value?.Trim(), out _)))
        {
            failures.Add(
                $"{propertyName} contains '{value}', which is not an IP address. " +
                "Fix: use an exact address such as 203.0.113.7; use the IpRanges list for CIDR ranges.");
        }
    }

    private static void ValidateCidrRanges(IEnumerable<string>? values, string propertyName, List<string> failures)
    {
        if (values is null)
        {
            return;
        }

        foreach (var value in values.Where(value => !CidrRange.TryParse(value, out _)))
        {
            failures.Add(
                $"{propertyName} contains '{value}', which is not a CIDR range. " +
                "Fix: use network/prefix notation such as 203.0.113.0/24 or 2001:db8::/32.");
        }
    }

    private static void ValidateCountries(IEnumerable<string>? values, string propertyName, List<string> failures)
    {
        if (values is null)
        {
            return;
        }

        foreach (var value in values.Where(value => CountryResolver.Normalize(value) is null))
        {
            failures.Add(
                $"{propertyName} contains '{value}', which is not a two-letter country code. " +
                "Fix: use an ISO 3166-1 alpha-2 code such as NL, BE or US.");
        }
    }

    private static void ValidateCountryOverlap(RequestBlockingOptions options, List<string> failures)
    {
        if (options.AllowedCountries is null || options.BlockedCountries is null)
        {
            return;
        }

        var blocked = options.BlockedCountries
            .Select(CountryResolver.Normalize)
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);

        foreach (var normalized in options.AllowedCountries
                     .Select(CountryResolver.Normalize)
                     .OfType<string>()
                     .Where(blocked.Contains))
        {
            failures.Add(
                $"Country '{normalized}' appears in both AllowedCountries and BlockedCountries, so the rule is ambiguous. " +
                "Fix: list a country in only one of the two lists.");
        }
    }

    private static void ValidateTokens(IEnumerable<string>? values, string propertyName, List<string> failures)
    {
        if (values is null)
        {
            return;
        }

        foreach (var value in values.Where(string.IsNullOrWhiteSpace))
        {
            failures.Add(
                $"{propertyName} contains an empty entry '{value}'. " +
                "Fix: remove the empty entry; an empty token would match every request.");
        }
    }

    private static void ValidateExcludedPaths(IEnumerable<string>? values, List<string> failures)
    {
        if (values is null)
        {
            return;
        }

        foreach (var value in values.Where(value => string.IsNullOrWhiteSpace(value) || !value.TrimStart().StartsWith('/')))
        {
            failures.Add(
                $"ExcludedPaths contains '{value}', which is not a path. " +
                "Fix: use a rooted prefix such as /health or /api/public.");
        }
    }

    private static void ValidateHeaderTrust(RequestBlockingOptions options, List<string> failures)
    {
        var hasTrustedProxies = options.TrustedProxyIpRanges is { Count: > 0 };

        if (!string.IsNullOrWhiteSpace(options.ClientIpHeaderName) && !hasTrustedProxies)
        {
            failures.Add(
                $"ClientIpHeaderName '{options.ClientIpHeaderName}' is configured without TrustedProxyIpRanges, " +
                "so any client could spoof its address and bypass every rule. " +
                "Fix: add your proxy or edge CIDR ranges to TrustedProxyIpRanges, or use app.UseForwardedHeaders() " +
                "before UseSafeWebCoreRequestBlocking() and leave ClientIpHeaderName empty.");
        }

        if (!string.IsNullOrWhiteSpace(options.CountryHeaderName) && !hasTrustedProxies)
        {
            failures.Add(
                $"CountryHeaderName '{options.CountryHeaderName}' is configured without TrustedProxyIpRanges, " +
                "so any client could spoof its country and bypass every country rule. " +
                "Fix: add your proxy or edge CIDR ranges to TrustedProxyIpRanges.");
        }
    }

    private static void ValidateBlockPage(RequestBlockingOptions options, List<string> failures)
    {
        if (options.HtmlPageBody is not null && string.IsNullOrWhiteSpace(options.HtmlPageBody))
        {
            failures.Add(
                "HtmlPageBody is whitespace while UseHtmlPageForBrowsers may serve it. " +
                "Fix: remove the value to use the built-in page, or set real HTML.");
        }

        var contentType = options.HtmlContentType;
        if (string.IsNullOrWhiteSpace(contentType))
        {
            // An empty value falls back to text/html; charset=utf-8 at runtime.
            return;
        }

        if (!contentType.Contains('/', StringComparison.Ordinal)
            || contentType.Contains('\r')
            || contentType.Contains('\n'))
        {
            failures.Add(
                $"HtmlContentType '{contentType}' is not a valid content type. " +
                "Fix: use a value such as text/html; charset=utf-8.");
        }
    }

    private static void ValidateAutoBan(AutoBanOptions autoBan, List<string> failures)
    {
        if (autoBan is null)
        {
            failures.Add("AutoBan is null. Fix: remove the assignment so the default AutoBanOptions instance is used.");
            return;
        }

        if (!autoBan.Enabled)
        {
            return;
        }

        if (autoBan.Threshold < 1)
        {
            failures.Add(
                $"AutoBan.Threshold {autoBan.Threshold} never bans anyone. " +
                "Fix: use 1 or higher, for example 10.");
        }

        if (autoBan.Window <= TimeSpan.Zero)
        {
            failures.Add(
                "AutoBan.Window must be positive. " +
                "Fix: use a window such as 00:05:00.");
        }

        if (autoBan.BanDuration <= TimeSpan.Zero)
        {
            failures.Add(
                "AutoBan.BanDuration must be positive. " +
                "Fix: use a duration such as 00:30:00.");
        }

        if (autoBan.CountSuspiciousStatusCodes)
        {
            if (autoBan.SuspiciousStatusCodes is null or { Count: 0 })
            {
                failures.Add(
                    "AutoBan.CountSuspiciousStatusCodes is enabled while SuspiciousStatusCodes is empty. " +
                    "Fix: add status codes such as 401, 403 and 404, or disable CountSuspiciousStatusCodes.");
                return;
            }

            foreach (var statusCode in autoBan.SuspiciousStatusCodes.Where(code => code is < 100 or > 599))
            {
                failures.Add(
                    $"AutoBan.SuspiciousStatusCodes contains {statusCode}, which is not an HTTP status code. " +
                    "Fix: use values between 100 and 599.");
            }
        }
    }
}
