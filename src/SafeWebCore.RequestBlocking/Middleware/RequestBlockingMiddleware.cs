using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Attributes;
using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Models;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Middleware;

/// <summary>
/// Rejects requests that match the configured <see cref="RequestBlockingOptions"/> before they reach your
/// endpoints, and optionally auto-bans repeat offenders.
/// </summary>
/// <remarks>
/// <para>
/// Registered with <c>app.UseSafeWebCoreRequestBlocking()</c>. Place it as early as possible in the pipeline —
/// directly after exception handling and forwarded headers — so a blocked request costs as little work as possible.
/// </para>
/// <para>
/// Allowed requests are passed through untouched; the middleware never modifies request or response for them.
/// </para>
/// </remarks>
public sealed class RequestBlockingMiddleware
{
    /// <summary>Response header that names the block reason when <see cref="RequestBlockingOptions.EmitBlockReasonHeader"/> is enabled.</summary>
    public const string BlockedReasonHeaderName = "X-SafeWebCore-Blocked";

    private readonly RequestDelegate _next;
    private readonly IOptionsMonitor<RequestBlockingOptions> _options;
    private readonly IClientCountryResolver _countryResolver;
    private readonly IIpBanStore _banStore;
    private readonly BlockedRequestDispatcher _dispatcher;
    private readonly RequestBlockingMetrics _metrics;
    private readonly TimeProvider _timeProvider;
    private readonly Lock _sync = new();
    private RequestBlockingOptions? _cachedOptions;
    private CompiledBlockingRules? _cachedRules;

    /// <summary>
    /// Creates the middleware.
    /// </summary>
    /// <param name="next">The next middleware in the pipeline.</param>
    /// <param name="options">The blocking options, observed so configuration reloads apply.</param>
    /// <param name="countryResolver">The country resolver used by country rules.</param>
    /// <param name="banStore">The store that answers "is this address banned?".</param>
    /// <param name="dispatcher">The dispatcher that forwards blocked requests to the sinks.</param>
    /// <param name="metrics">The opt-in metrics counters.</param>
    /// <param name="timeProvider">The clock used for event timestamps.</param>
    public RequestBlockingMiddleware(
        RequestDelegate next,
        IOptionsMonitor<RequestBlockingOptions> options,
        IClientCountryResolver countryResolver,
        IIpBanStore banStore,
        BlockedRequestDispatcher dispatcher,
        RequestBlockingMetrics metrics,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(countryResolver);
        ArgumentNullException.ThrowIfNull(banStore);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _next = next;
        _options = options;
        _countryResolver = countryResolver;
        _banStore = banStore;
        _dispatcher = dispatcher;
        _metrics = metrics;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Evaluates the blocking rules and either rejects the request or calls the next middleware.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var options = _options.CurrentValue;
        if (!options.Enabled
            || context.GetEndpoint()?.Metadata.GetMetadata<SkipRequestBlockingAttribute>() is not null)
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var rules = GetRules(options);
        var path = context.Request.Path;

        if (rules.IsExcluded(path))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var clientIp = ClientIpResolver.Resolve(context, options, rules.TrustedProxies);
        if (rules.IsAllowedIp(clientIp))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var autoBan = options.AutoBan;
        var isBanned = rules.HasAutoBan && clientIp is not null && _banStore.IsBanned(clientIp);
        var countryCode = rules.HasCountryRules
            ? CountryResolver.Resolve(context, options, rules.TrustedProxies, _countryResolver, clientIp)
            : null;

        var userAgent = context.Request.Headers.UserAgent.ToString();
        var decision = rules.Evaluate(clientIp, countryCode, userAgent, path, isBanned);

        if (decision.IsBlocked)
        {
            if (rules.HasAutoBan
                && autoBan.CountBlockedRequests
                && decision.Reason != BlockReason.AutoBan
                && clientIp is not null)
            {
                RegisterAutoBan(context, autoBan, clientIp, countryCode);
            }

            await RejectAsync(context, options, decision.Reason, clientIp, countryCode, userAgent).ConfigureAwait(false);
            return;
        }

        await _next(context).ConfigureAwait(false);

        if (rules.HasAutoBan
            && autoBan.CountSuspiciousStatusCodes
            && clientIp is not null
            && autoBan.SuspiciousStatusCodes is { Count: > 0 } suspiciousStatusCodes
            && suspiciousStatusCodes.Contains(context.Response.StatusCode))
        {
            RegisterAutoBan(context, autoBan, clientIp, countryCode);
        }
    }

    private async Task RejectAsync(
        HttpContext context,
        RequestBlockingOptions options,
        BlockReason reason,
        IPAddress? clientIp,
        string? countryCode,
        string? userAgent)
    {
        var tags = new TagList
        {
            { "reason", reason.ToString() },
            { "country", countryCode ?? "unknown" }
        };
        _metrics.BlockedRequests.Add(1, tags);

        var isBrowserRequest = BrowserRequestDetector.IsBrowserRequest(context);
        var path = context.Request.Path.Value ?? "/";

        if (options.EmitBlockReasonHeader)
        {
            context.Response.Headers[BlockedReasonHeaderName] = reason.ToString();
        }

        context.Response.StatusCode = options.StatusCode;

        if (options.UseHtmlPageForBrowsers && isBrowserRequest)
        {
            var page = string.IsNullOrWhiteSpace(options.HtmlPageBody)
                ? BlockPageRenderer.DefaultHtmlPage
                : options.HtmlPageBody;

            var html = BlockPageRenderer.RenderHtml(
                page,
                reason.ToString(),
                options.StatusCode,
                context.TraceIdentifier,
                clientIp?.ToString(),
                countryCode,
                path);

            // A blocked page is never cacheable: an edge must not hand it to a visitor from an allowed country.
            context.Response.Headers.CacheControl = "no-store";
            context.Response.ContentType = string.IsNullOrWhiteSpace(options.HtmlContentType)
                ? "text/html; charset=utf-8"
                : options.HtmlContentType;

            await context.Response.WriteAsync(html, context.RequestAborted).ConfigureAwait(false);
        }
        else if (!string.IsNullOrEmpty(options.ResponseBody))
        {
            var body = BlockPageRenderer.RenderPlainText(
                options.ResponseBody,
                reason.ToString(),
                options.StatusCode,
                context.TraceIdentifier,
                clientIp?.ToString(),
                countryCode,
                path);

            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync(body, context.RequestAborted).ConfigureAwait(false);
        }
        else
        {
            context.Response.ContentLength = 0;
        }

        if (options.LogBlockedRequests)
        {
            Dispatch(context, reason, clientIp, countryCode, userAgent, isBrowserRequest);
        }
    }

    private void RegisterAutoBan(
        HttpContext context,
        AutoBanOptions autoBan,
        IPAddress clientIp,
        string? countryCode)
    {
        var bannedNow = _banStore.RecordSuspiciousHit(
            clientIp,
            autoBan.Threshold,
            autoBan.Window,
            autoBan.BanDuration);

        if (!bannedNow)
        {
            return;
        }

        _metrics.AutoBans.Add(1);
        Dispatch(
            context,
            BlockReason.AutoBan,
            clientIp,
            countryCode,
            context.Request.Headers.UserAgent.ToString(),
            BrowserRequestDetector.IsBrowserRequest(context));
    }

    private void Dispatch(
        HttpContext context,
        BlockReason reason,
        IPAddress? clientIp,
        string? countryCode,
        string? userAgent,
        bool isBrowserRequest)
    {
        _dispatcher.Dispatch(new BlockedRequestEvent
        {
            Reason = reason,
            IpAddress = clientIp?.ToString(),
            Path = context.Request.Path.Value ?? string.Empty,
            Method = context.Request.Method,
            CountryCode = countryCode,
            UserAgent = userAgent,
            IsBrowserRequest = isBrowserRequest,
            Timestamp = _timeProvider.GetUtcNow()
        });
    }

    private CompiledBlockingRules GetRules(RequestBlockingOptions options)
    {
        if (ReferenceEquals(_cachedOptions, options) && _cachedRules is not null)
        {
            return _cachedRules;
        }

        lock (_sync)
        {
            if (ReferenceEquals(_cachedOptions, options) && _cachedRules is not null)
            {
                return _cachedRules;
            }

            var rules = new CompiledBlockingRules(options);
            _cachedRules = rules;
            _cachedOptions = options;
            return rules;
        }
    }
}
