namespace SafeWebCore.RequestBlocking.Options;

/// <summary>
/// Configuration for <c>RequestBlockingMiddleware</c>: the rules that decide — before your endpoints
/// run — whether a request is rejected.
/// </summary>
/// <remarks>
/// <para>
/// The simplest configurations are one-liners:
/// </para>
/// <code>
/// builder.Services.AddSafeWebCoreRequestBlocking(o =&gt; o.AllowOnlyNetherlands());
/// </code>
/// <code>
/// builder.Services.AddSafeWebCoreRequestBlocking(o =&gt;
/// {
///     o.BlockCountries("US", "CN", "RU");
///     o.BlockIpRanges("203.0.113.0/24");
///     o.BlockUserAgentTokens("sqlmap", "nikto", "masscan");
/// });
/// </code>
/// <para>
/// Decision order, first match wins: excluded paths, then <see cref="AllowedIpAddresses"/> /
/// <see cref="AllowedIpRanges"/> (an explicit bypass), then an active auto-ban, then
/// <see cref="BlockedIpAddresses"/>, <see cref="BlockedIpRanges"/>, <see cref="BlockedUserAgentTokens"/>,
/// <see cref="BlockedPathPatterns"/> and finally the country rules.
/// </para>
/// <para>
/// The middleware only inspects the request; it never changes a request that is allowed through.
/// </para>
/// </remarks>
public sealed class RequestBlockingOptions
{
    /// <summary>
    /// Configuration section path used by default when binding from
    /// <see cref="Microsoft.Extensions.Configuration.IConfiguration"/>.
    /// </summary>
    public const string DefaultSectionName = "SafeWebCore:RequestBlocking";

    /// <summary>
    /// Enables the blocking middleware. Default: <see langword="true"/>.
    /// Set to <see langword="false"/> to keep the registration and disable the rules (for example per environment).
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// IP addresses that always pass, even when a country, user-agent or path rule would block them.
    /// Use this for your office, monitoring or partner addresses.
    /// </summary>
    public List<string> AllowedIpAddresses { get; set; } = [];

    /// <summary>
    /// CIDR ranges (IPv4 or IPv6) that always pass, even when a country, user-agent or path rule would block them.
    /// </summary>
    public List<string> AllowedIpRanges { get; set; } = [];

    /// <summary>
    /// IP addresses that are always blocked.
    /// </summary>
    public List<string> BlockedIpAddresses { get; set; } = [];

    /// <summary>
    /// CIDR ranges (IPv4 or IPv6) that are always blocked, for example a hosting provider or scanner network.
    /// </summary>
    public List<string> BlockedIpRanges { get; set; } = [];

    /// <summary>
    /// ISO 3166-1 alpha-2 country codes that are allowed. When this list is not empty, every request from
    /// another country is blocked — this is the "Netherlands only" mode.
    /// Use <see cref="BlockUnknownCountry"/> to also reject requests whose country cannot be resolved.
    /// </summary>
    public List<string> AllowedCountries { get; set; } = [];

    /// <summary>
    /// ISO 3166-1 alpha-2 country codes that are blocked. Combine with <see cref="AllowedCountries"/> only
    /// when you deliberately want a deny-list inside an allow-list.
    /// </summary>
    public List<string> BlockedCountries { get; set; } = [];

    /// <summary>
    /// Case-insensitive fragments of the <c>User-Agent</c> header that are blocked, for example
    /// <c>sqlmap</c>, <c>nikto</c>, <c>masscan</c> or <c>zgrab</c>.
    /// </summary>
    public List<string> BlockedUserAgentTokens { get; set; } = [];

    /// <summary>
    /// Path patterns that are blocked. <c>*</c> matches any sequence of characters, so <c>/wp-admin*</c>,
    /// <c>*.php</c> and <c>/xmlrpc.php</c> all work.
    /// </summary>
    public List<string> BlockedPathPatterns { get; set; } = [];

    /// <summary>
    /// Path prefixes that are never blocked, for example <c>/health</c> or <c>/api/public</c>.
    /// Evaluated before every other rule.
    /// </summary>
    public List<string> ExcludedPaths { get; set; } = [];

    /// <summary>
    /// When <see langword="true"/>, a request whose country cannot be resolved is rejected while
    /// <see cref="AllowedCountries"/> is in use. Default: <see langword="false"/>, so a missing geo-IP
    /// answer never locks out real visitors.
    /// </summary>
    public bool BlockUnknownCountry { get; set; }

    /// <summary>
    /// Name of a request header that carries the country code of the client, for example
    /// <c>CF-IPCountry</c> (Cloudflare) or an equivalent edge header.
    /// Leave empty to resolve countries through <see cref="Abstractions.IClientCountryResolver"/> instead.
    /// </summary>
    /// <remarks>
    /// The header is only read when the request arrives from one of the
    /// <see cref="TrustedProxyIpRanges"/>, so a client that sends the header itself is ignored.
    /// </remarks>
    public string CountryHeaderName { get; set; } = string.Empty;

    /// <summary>
    /// Name of a request header that carries the original client IP address, for example
    /// <c>CF-Connecting-IP</c> or <c>X-Forwarded-For</c>. Leave empty to use
    /// <see cref="Microsoft.AspNetCore.Http.ConnectionInfo.RemoteIpAddress"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Only read when the request arrives from one of the <see cref="TrustedProxyIpRanges"/>.
    /// Configuring this header without trusted proxy ranges is rejected at startup.
    /// </para>
    /// <para>
    /// Behind Azure App Service, IIS or a plain reverse proxy, prefer the framework's forwarded-headers
    /// middleware (<c>app.UseForwardedHeaders()</c>) before this middleware instead of this option.
    /// </para>
    /// </remarks>
    public string ClientIpHeaderName { get; set; } = string.Empty;

    /// <summary>
    /// CIDR ranges of your own proxies, load balancers or edge providers. Header-based values
    /// (<see cref="ClientIpHeaderName"/>, <see cref="CountryHeaderName"/>) are only trusted when the
    /// immediate remote address falls inside one of these ranges.
    /// </summary>
    public List<string> TrustedProxyIpRanges { get; set; } = [];

    /// <summary>
    /// Status code returned for a blocked request. Default: <c>403</c> (Forbidden).
    /// </summary>
    public int StatusCode { get; set; } = Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden;

    /// <summary>
    /// Optional plain-text body returned with a blocked request. When empty, the response has no body.
    /// </summary>
    /// <remarks>
    /// The body is sent to every blocked client, browser or machine. To show a real page to visitors while
    /// keeping API responses body-less, use <see cref="UseHtmlPageForBrowsers"/> instead (or as well).
    /// The placeholders <c>{reason}</c>, <c>{statusCode}</c>, <c>{requestId}</c>, <c>{ipAddress}</c>,
    /// <c>{country}</c> and <c>{path}</c> are replaced per request.
    /// </remarks>
    public string? ResponseBody { get; set; }

    /// <summary>
    /// When <see langword="true"/>, a **browser** navigation receives an HTML page instead of the bare status
    /// code, while API calls, scripts and probes keep receiving only <see cref="StatusCode"/>.
    /// Default: <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A request counts as a browser when it sends <c>Accept: text/html</c> and, if Fetch Metadata is present,
    /// <c>Sec-Fetch-Mode: navigate</c>. A request without an <c>Accept</c> header (curl, an SDK, most health
    /// probes) is treated as a machine.
    /// </para>
    /// <para>
    /// The page is <see cref="HtmlPageBody"/> when set, otherwise a built-in self-contained page. The page is
    /// sent with <c>Cache-Control: no-store</c> so an edge cache never serves it to someone else.
    /// </para>
    /// </remarks>
    public bool UseHtmlPageForBrowsers { get; set; }

    /// <summary>
    /// The HTML served to a browser when <see cref="UseHtmlPageForBrowsers"/> is enabled. Leave
    /// <see langword="null"/> to use the built-in page, or build one with <c>UseBlockedHtmlPage(...)</c> /
    /// <c>UseBlockedHtmlPageFromFile(...)</c>.
    /// </summary>
    /// <remarks>
    /// Supported placeholders: <c>{reason}</c>, <c>{statusCode}</c>, <c>{requestId}</c>, <c>{ipAddress}</c>,
    /// <c>{country}</c> and <c>{path}</c>. Values are HTML-encoded before substitution.
    /// Keep the page self-contained (inline CSS, no external scripts): the request is blocked, so nothing
    /// else on the site is guaranteed to load.
    /// </remarks>
    public string? HtmlPageBody { get; set; }

    /// <summary>
    /// The content type of the browser page. Default: <c>text/html; charset=utf-8</c>.
    /// </summary>
    public string HtmlContentType { get; set; } = "text/html; charset=utf-8";

    /// <summary>
    /// Adds an <c>X-SafeWebCore-Blocked</c> response header with the block reason. Default: <see langword="false"/>,
    /// so a blocked client cannot learn which rule it triggered.
    /// </summary>
    public bool EmitBlockReasonHeader { get; set; }

    /// <summary>
    /// Sends every blocked request to the registered <see cref="Abstractions.IBlockedRequestSink"/> implementations,
    /// including the default logging sink. Default: <see langword="true"/>.
    /// </summary>
    public bool LogBlockedRequests { get; set; } = true;

    /// <summary>
    /// Opt-in auto-ban that escalates repeat offenders from "blocked request" to "blocked address".
    /// </summary>
    public AutoBanOptions AutoBan { get; set; } = new();
}
