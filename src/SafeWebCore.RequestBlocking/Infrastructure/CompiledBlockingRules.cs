using System.Net;
using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Models;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// The options compiled into lookup structures once, so a request costs a few set lookups and, at worst,
/// a linear scan over the configured ranges and patterns.
/// </summary>
internal sealed class CompiledBlockingRules
{
    private readonly IpRuleSet _allowedIps;
    private readonly IpRuleSet _blockedAddresses;
    private readonly IpRuleSet _blockedRanges;
    private readonly HashSet<string> _allowedCountries;
    private readonly HashSet<string> _blockedCountries;
    private readonly string[] _blockedUserAgentTokens;
    private readonly string[] _blockedPathPatterns;
    private readonly PathString[] _excludedPaths;
    private readonly bool _blockUnknownCountry;

    /// <summary>
    /// Compiles <paramref name="options"/> into immutable lookup structures.
    /// </summary>
    /// <param name="options">The blocking options.</param>
    public CompiledBlockingRules(RequestBlockingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _allowedIps = new IpRuleSet(options.AllowedIpAddresses, options.AllowedIpRanges);
        _blockedAddresses = new IpRuleSet(options.BlockedIpAddresses, null);
        _blockedRanges = new IpRuleSet(null, options.BlockedIpRanges);
        TrustedProxies = new IpRuleSet(null, options.TrustedProxyIpRanges);
        _allowedCountries = ToCountrySet(options.AllowedCountries);
        _blockedCountries = ToCountrySet(options.BlockedCountries);
        _blockedUserAgentTokens = ToTrimmedArray(options.BlockedUserAgentTokens);
        _blockedPathPatterns = ToTrimmedArray(options.BlockedPathPatterns);
        _excludedPaths = ToPathArray(options.ExcludedPaths);
        _blockUnknownCountry = options.BlockUnknownCountry;
        HasAutoBan = options.AutoBan is { Enabled: true };
        HasAllowedCountries = _allowedCountries.Count > 0;
    }

    /// <summary>Whether an allow-list of countries is configured.</summary>
    public bool HasAllowedCountries { get; }

    /// <summary>Whether any country rule is configured, so country resolution can be skipped otherwise.</summary>
    public bool HasCountryRules => _allowedCountries.Count > 0 || _blockedCountries.Count > 0;

    /// <summary>Whether the auto-ban is enabled.</summary>
    public bool HasAutoBan { get; }

    /// <summary>The parsed trusted proxy ranges used to decide whether a header may be believed.</summary>
    public IpRuleSet TrustedProxies { get; }

    /// <summary>
    /// Returns <see langword="true"/> when the path is explicitly exempt from blocking.
    /// </summary>
    /// <param name="path">The request path.</param>
    /// <returns><see langword="true"/> when the path is excluded.</returns>
    public bool IsExcluded(PathString path)
        => Array.Exists(_excludedPaths, excludedPath => path.StartsWithSegments(excludedPath, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Returns <see langword="true"/> when the address is on the unconditional bypass list.
    /// </summary>
    /// <param name="clientIp">The client IP address.</param>
    /// <returns><see langword="true"/> when the address always passes.</returns>
    public bool IsAllowedIp(IPAddress? clientIp) => _allowedIps.Contains(clientIp);

    /// <summary>
    /// Evaluates every rule in order and returns the first match.
    /// </summary>
    /// <param name="clientIp">The resolved client IP address.</param>
    /// <param name="countryCode">The resolved country code, or <see langword="null"/>.</param>
    /// <param name="userAgent">The <c>User-Agent</c> header value.</param>
    /// <param name="path">The request path.</param>
    /// <param name="isBanned">Whether the auto-ban store reports an active ban for the address.</param>
    /// <returns>The resulting decision.</returns>
    public BlockDecision Evaluate(
        IPAddress? clientIp,
        string? countryCode,
        string? userAgent,
        PathString path,
        bool isBanned)
    {
        if (clientIp is not null && _allowedIps.Contains(clientIp))
        {
            return BlockDecision.Allow;
        }

        if (isBanned)
        {
            return BlockDecision.Block(BlockReason.AutoBan);
        }

        if (_blockedAddresses.ContainsAddress(clientIp))
        {
            return BlockDecision.Block(BlockReason.IpAddress);
        }

        if (_blockedRanges.ContainsRange(clientIp))
        {
            return BlockDecision.Block(BlockReason.IpRange);
        }

        if (userAgent is not null && MatchesUserAgentToken(userAgent))
        {
            return BlockDecision.Block(BlockReason.UserAgent);
        }

        if (MatchesBlockedPath(path))
        {
            return BlockDecision.Block(BlockReason.Path);
        }

        return EvaluateCountry(countryCode);
    }

    private BlockDecision EvaluateCountry(string? countryCode)
    {
        if (_allowedCountries.Count > 0)
        {
            if (countryCode is null)
            {
                return _blockUnknownCountry
                    ? BlockDecision.Block(BlockReason.Country)
                    : BlockDecision.Allow;
            }

            if (!_allowedCountries.Contains(countryCode))
            {
                return BlockDecision.Block(BlockReason.Country);
            }
        }

        if (countryCode is not null && _blockedCountries.Contains(countryCode))
        {
            return BlockDecision.Block(BlockReason.Country);
        }

        return BlockDecision.Allow;
    }

    private bool MatchesUserAgentToken(string userAgent)
        => Array.Exists(_blockedUserAgentTokens, token => userAgent.Contains(token, StringComparison.OrdinalIgnoreCase));

    private bool MatchesBlockedPath(PathString path)
    {
        var value = path.Value;
        return _blockedPathPatterns.Length > 0
            && value is not null
            && Array.Exists(_blockedPathPatterns, pattern => WildcardMatcher.IsMatch(value, pattern));
    }

    private static HashSet<string> ToCountrySet(IEnumerable<string>? countryCodes)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (countryCodes is null)
        {
            return set;
        }

        foreach (var normalized in countryCodes.Select(CountryResolver.Normalize).OfType<string>())
        {
            set.Add(normalized);
        }

        return set;
    }

    private static string[] ToTrimmedArray(IEnumerable<string>? values)
        => values is null
            ? []
            : [.. values.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim())];

    private static PathString[] ToPathArray(IEnumerable<string>? values)
        => values is null
            ? []
            : [.. ToTrimmedArray(values).Where(value => value.StartsWith('/')).Select(value => new PathString(value))];
}
