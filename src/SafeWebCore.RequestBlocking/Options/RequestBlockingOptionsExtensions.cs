using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Presets;

namespace SafeWebCore.RequestBlocking.Options;

/// <summary>
/// Short, chainable helpers for <see cref="RequestBlockingOptions"/> so the common cases stay one-liners.
/// </summary>
public static class RequestBlockingOptionsExtensions
{
    /// <summary>
    /// Replaces <see cref="RequestBlockingOptions.AllowedCountries"/> with <paramref name="countryCodes"/>:
    /// only traffic from those countries is allowed, everything else is blocked.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="countryCodes">ISO 3166-1 alpha-2 country codes, for example <c>"NL"</c>.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions AllowOnlyCountries(this RequestBlockingOptions options, params string[] countryCodes)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(countryCodes);

        options.AllowedCountries.Clear();
        options.AllowedCountries.AddRange(countryCodes);
        return options;
    }

    /// <summary>
    /// Allows the Netherlands only. Shorthand for <c>AllowOnlyCountries(CountryPresets.Netherlands)</c>.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions AllowOnlyNetherlands(this RequestBlockingOptions options)
        => options.AllowOnlyCountries(CountryPresets.Netherlands);

    /// <summary>
    /// Allows the Benelux only (Netherlands, Belgium, Luxembourg).
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions AllowOnlyBenelux(this RequestBlockingOptions options)
        => options.AllowOnlyCountries(CountryPresets.Benelux);

    /// <summary>
    /// Allows the European Union only.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions AllowOnlyEuropeanUnion(this RequestBlockingOptions options)
        => options.AllowOnlyCountries(CountryPresets.EuropeanUnion);

    /// <summary>
    /// Adds country codes to <see cref="RequestBlockingOptions.BlockedCountries"/>.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="countryCodes">ISO 3166-1 alpha-2 country codes.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions BlockCountries(this RequestBlockingOptions options, params string[] countryCodes)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(countryCodes);

        options.BlockedCountries.AddRange(countryCodes);
        return options;
    }

    /// <summary>
    /// Adds CIDR ranges to <see cref="RequestBlockingOptions.BlockedIpRanges"/>.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="cidrRanges">CIDR ranges such as <c>203.0.113.0/24</c>.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions BlockIpRanges(this RequestBlockingOptions options, params string[] cidrRanges)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(cidrRanges);

        options.BlockedIpRanges.AddRange(cidrRanges);
        return options;
    }

    /// <summary>
    /// Adds IP addresses to <see cref="RequestBlockingOptions.BlockedIpAddresses"/>.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="ipAddresses">IP addresses to block.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions BlockIpAddresses(this RequestBlockingOptions options, params string[] ipAddresses)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(ipAddresses);

        options.BlockedIpAddresses.AddRange(ipAddresses);
        return options;
    }

    /// <summary>
    /// Adds IP addresses to <see cref="RequestBlockingOptions.AllowedIpAddresses"/>, the unconditional bypass.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="ipAddresses">IP addresses that must never be blocked.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions AllowIpAddresses(this RequestBlockingOptions options, params string[] ipAddresses)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(ipAddresses);

        options.AllowedIpAddresses.AddRange(ipAddresses);
        return options;
    }

    /// <summary>
    /// Adds CIDR ranges to <see cref="RequestBlockingOptions.AllowedIpRanges"/>, the unconditional bypass.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="cidrRanges">CIDR ranges that must never be blocked.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions AllowIpRanges(this RequestBlockingOptions options, params string[] cidrRanges)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(cidrRanges);

        options.AllowedIpRanges.AddRange(cidrRanges);
        return options;
    }

    /// <summary>
    /// Adds fragments to <see cref="RequestBlockingOptions.BlockedUserAgentTokens"/>.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="tokens">Case-insensitive user-agent fragments.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions BlockUserAgentTokens(this RequestBlockingOptions options, params string[] tokens)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(tokens);

        options.BlockedUserAgentTokens.AddRange(tokens);
        return options;
    }

    /// <summary>
    /// Adds wildcard patterns to <see cref="RequestBlockingOptions.BlockedPathPatterns"/>.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="patterns">Patterns such as <c>/wp-admin*</c> or <c>*.php</c>.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions BlockPaths(this RequestBlockingOptions options, params string[] patterns)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(patterns);

        options.BlockedPathPatterns.AddRange(patterns);
        return options;
    }

    /// <summary>
    /// Adds path prefixes to <see cref="RequestBlockingOptions.ExcludedPaths"/>, which are never blocked.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="pathPrefixes">Path prefixes such as <c>/health</c>.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions ExcludePaths(this RequestBlockingOptions options, params string[] pathPrefixes)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pathPrefixes);

        options.ExcludedPaths.AddRange(pathPrefixes);
        return options;
    }

    /// <summary>
    /// Configures the edge country header (for example <c>CF-IPCountry</c>) and the proxy ranges that make it
    /// trustworthy, in a single call.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="headerName">The country header set by your edge.</param>
    /// <param name="trustedProxyRanges">CIDR ranges of the edge or your own reverse proxies.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions UseCountryHeader(
        this RequestBlockingOptions options,
        string headerName,
        params string[] trustedProxyRanges)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(headerName);

        options.CountryHeaderName = headerName;
        if (trustedProxyRanges is { Length: > 0 })
        {
            options.TrustedProxyIpRanges.AddRange(trustedProxyRanges);
        }

        return options;
    }

    /// <summary>
    /// Configures the client-IP header (for example <c>CF-Connecting-IP</c>) and the proxy ranges that make it
    /// trustworthy, in a single call.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="headerName">The header that carries the original client IP address.</param>
    /// <param name="trustedProxyRanges">CIDR ranges of the edge or your own reverse proxies.</param>
    /// <returns>The options instance for chaining.</returns>
    public static RequestBlockingOptions UseClientIpHeader(
        this RequestBlockingOptions options,
        string headerName,
        params string[] trustedProxyRanges)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(headerName);

        options.ClientIpHeaderName = headerName;
        if (trustedProxyRanges is { Length: > 0 })
        {
            options.TrustedProxyIpRanges.AddRange(trustedProxyRanges);
        }

        return options;
    }

    /// <summary>
    /// Serves a page to browsers while API calls and other machines keep receiving only the status code.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="title">The page heading.</param>
    /// <param name="message">The explanation shown to the visitor.</param>
    /// <param name="contactUrl">An optional contact link, for example <c>mailto:info@example.nl</c>.</param>
    /// <returns>The options instance for chaining.</returns>
    /// <remarks>
    /// The page is built as a minimal, self-contained document (inline CSS, no JavaScript, no external assets)
    /// and keeps the runtime placeholders such as <c>{requestId}</c>. Values are HTML-encoded.
    /// </remarks>
    public static RequestBlockingOptions UseBlockedHtmlPage(
        this RequestBlockingOptions options,
        string title,
        string message,
        string? contactUrl = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        options.UseHtmlPageForBrowsers = true;
        options.HtmlPageBody = BlockPageRenderer.BuildPage(title, message, contactUrl);
        return options;
    }

    /// <summary>
    /// Serves the HTML file at <paramref name="path"/> to browsers, while API calls and other machines keep
    /// receiving only the status code.
    /// </summary>
    /// <param name="options">The options instance.</param>
    /// <param name="path">The path of the HTML file to serve.</param>
    /// <returns>The options instance for chaining.</returns>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <remarks>
    /// The file is read once, here, so a missing page fails at startup instead of during an attack. Combine it
    /// with <c>Path.Combine(builder.Environment.ContentRootPath, "blocked.html")</c> to keep the page next to
    /// the application instead of relative to the working directory.
    /// </remarks>
    public static RequestBlockingOptions UseBlockedHtmlPageFromFile(this RequestBlockingOptions options, string path)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var html = File.ReadAllText(path);
        options.UseHtmlPageForBrowsers = true;
        options.HtmlPageBody = html;
        return options;
    }
}
