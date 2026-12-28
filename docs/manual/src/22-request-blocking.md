# 22. Request Blocking

Every other chapter hardens a response that is already being written. This one decides whether a response is written
at all. It exists for the incident that does not wait for a release: traffic from one country, one hosting range or one
scanner turns your logs into noise, and you need to stop it in minutes.

`SafeWebCore.RequestBlocking` is the companion package for that. It is additive and opt-in — installing it changes
nothing until the middleware is added and a rule is configured.

```bash
dotnet add package SafeWebCore.RequestBlocking
```

## What it decides, and in which order

| Rule | Blocks when | Reason |
| --- | --- | --- |
| `ExcludedPaths` | never (checked first) | — |
| `AllowedIpAddresses` / `AllowedIpRanges` | never (unconditional bypass) | — |
| auto-ban | the address is banned | `AutoBan` |
| `BlockedIpAddresses` | the client address is listed | `IpAddress` |
| `BlockedIpRanges` | the client address falls inside a CIDR range | `IpRange` |
| `BlockedUserAgentTokens` | the `User-Agent` contains a token | `UserAgent` |
| `BlockedPathPatterns` | the path matches a wildcard pattern | `Path` |
| `AllowedCountries` / `BlockedCountries` | the country is not allowed, or is denied | `Country` |

First match wins, so an explicit allow always beats a block. An allowed request is passed through untouched: no
header, no body and no status change.

```csharp
using SafeWebCore.RequestBlocking.Extensions;

builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.AllowOnlyNetherlands();
    o.ExcludePaths("/health", "/healthz");
    o.BlockUserAgentTokens("sqlmap", "nikto", "masscan");
    o.BlockPaths("/wp-admin*", "xmlrpc.php", "*.php");
});

var app = builder.Build();
app.UseSafeWebCoreRequestBlocking();
```

Register the middleware as early as possible — directly after `UseForwardedHeaders()` and exception handling — so a
blocked request costs as little work as possible. `AllowOnlyNetherlands()` is shorthand for
`AllowOnlyCountries(CountryPresets.Netherlands)`; `AllowOnlyBenelux()` and `AllowOnlyEuropeanUnion()` exist for the
wider variants, and `CountryPresets` exposes the lists if you want to compose your own.

## Where the country comes from

Two sources, and both are explicit:

1. **An edge header.** Cloudflare sets `CF-IPCountry`, Azure Front Door has an equivalent. Configure the header *and*
   the proxy ranges that make it trustworthy in one call:

   ```csharp
   o.UseCountryHeader("CF-IPCountry", "173.245.48.0/20", "103.21.244.0/22");
   ```

2. **Your own resolver.** Implement `IClientCountryResolver` against MaxMind, IP2Location or an internal service:

   ```csharp
   public sealed class MaxMindCountryResolver(IGeoIpDatabase database) : IClientCountryResolver
   {
       public string? GetCountryCode(IPAddress ip) => database.Lookup(ip)?.CountryCode;
   }

   builder.Services.AddSafeWebCoreRequestBlocking(o => o.AllowOnlyNetherlands());
   builder.Services.AddSafeWebCoreRequestBlockingCountryResolver<MaxMindCountryResolver>();
   ```

A header is only read when the immediate remote address is inside `TrustedProxyIpRanges`; without that check any
client could send `CF-IPCountry: NL` and walk through. The startup validator therefore refuses a configured header
without trusted ranges, and refuses `ClientIpHeaderName` without them too.

A country that cannot be resolved is **allowed** by default, so a geo-IP gap or a resolver outage never locks out real
visitors. Set `BlockUnknownCountry = true` when you want the opposite trade-off.

> Behind IIS, Azure App Service, YARP or Nginx, call `app.UseForwardedHeaders()` before this middleware (or configure
> `ClientIpHeaderName` with the proxy ranges). Without it the "client" is your proxy, and every rule blocks the wrong
> address.

## One page for people, one status code for machines

A blocked visitor who sees a bare `403` assumes the site is broken; a blocked API call must not receive an HTML page it
cannot parse. The package answers both, from one rule set, by looking at who is asking.

| Signal | Browser page | Machine / API |
| --- | --- | --- |
| `Accept` contains `text/html` | yes | — |
| no `Accept` header (curl, SDK, probe) | — | yes |
| `Sec-Fetch-Mode: navigate` | yes | — |
| `Sec-Fetch-Mode: cors` / `no-cors` / `same-origin` | — | yes |
| `X-Requested-With: XMLHttpRequest` | — | yes |

The default is the quiet one: **only the status code**, for everyone. Turning the page on is one property:

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.AllowOnlyNetherlands();

    // Browsers get a page; API calls still get only the status code.
    o.UseBlockedHtmlPage(
        "Geen toegang",
        "Deze site is alleen bereikbaar vanuit Nederland. Gebruikt u een VPN of een buitenlands netwerk, schakel die dan uit.",
        "mailto:info@example.nl");
});
```

`UseBlockedHtmlPage` builds a minimal, self-contained document — inline CSS, no JavaScript, no external assets — so it
still renders when nothing else from your site can load. It keeps the runtime placeholders, and `title`, `message` and
`contactUrl` are HTML-encoded for you.

Three more ways to set the page:

```csharp
o.UseHtmlPageForBrowsers = true;                       // the built-in page, no title to write
o.HtmlPageBody = "<h1>Blocked</h1><p>{requestId}</p>"; // your own markup
o.UseBlockedHtmlPageFromFile(                          // a file, read once at startup
    Path.Combine(builder.Environment.ContentRootPath, "blocked.html"));
```

`UseBlockedHtmlPageFromFile` throws at startup when the file is missing, which is where a typo belongs — not in the
middle of an attack.

### Placeholders

| Placeholder | Replaced with |
| --- | --- |
| `{reason}` | `Country`, `IpRange`, `UserAgent`, `Path`, `AutoBan`, … |
| `{statusCode}` | the configured `StatusCode`, `403` by default |
| `{requestId}` | `HttpContext.TraceIdentifier`, for support and log correlation |
| `{ipAddress}` | the resolved client address, or `unknown` |
| `{country}` | the resolved country code, or `unknown` |
| `{path}` | the request path |

Values are HTML-encoded in the page variant, so a request path such as `/x/<script>alert(1)</script>` cannot inject
markup into the page you serve. The page is sent with `Cache-Control: no-store`: an edge cache must never hand a
"blocked" page to a visitor from an allowed country.

### Response shapes

| Configuration | Browser | Machine |
| --- | --- | --- |
| `StatusCode = 403` (default) | `403`, no body | `403`, no body |
| `+ ResponseBody = "Blocked."` | `403`, plain text | `403`, plain text |
| `+ UseBlockedHtmlPage(...)` | `403`, HTML page | `403`, no body |
| `+ UseBlockedHtmlPage(...)` and `ResponseBody = "…"` | `403`, HTML page | `403`, plain text |

`ResponseBody` also supports the placeholders, without HTML encoding. The status code is the same for every client;
only the body differs. If you prefer a `404` (a blocked scanner learns less about your rules) set
`o.StatusCode = 404;`.

Verify both shapes in one command each:

```bash
# a browser navigation: expect 403 and an HTML body
curl -s -D - -o /tmp/body.html -H "Accept: text/html" https://www.example.nl/

# an API call: expect 403 and an empty body
curl -s -D - -o /tmp/body.json -H "Accept: application/json" https://www.example.nl/api/products
```

## Auto-ban: from blocked request to blocked address

Blocking every request from a range still costs a rule evaluation per request. The opt-in auto-ban escalates a repeat
offender to an address ban, after which one dictionary lookup answers the request.

```csharp
o.AutoBan.Enabled = true;
o.AutoBan.Threshold = 20;                    // suspicious requests inside the window
o.AutoBan.Window = TimeSpan.FromMinutes(5);
o.AutoBan.BanDuration = TimeSpan.FromHours(1);
o.AutoBan.CountSuspiciousStatusCodes = true; // also count 401/403/404 responses
```

| Option | Default | Meaning |
| --- | --- | --- |
| `Enabled` | **off** | Turn the auto-ban on |
| `Threshold` | `10` | Hits inside the window that trigger the ban |
| `Window` | `00:05:00` | Sliding window for the counter |
| `BanDuration` | `00:30:00` | How long the address stays banned |
| `CountBlockedRequests` | `true` | Count every blocked request as a hit |
| `CountSuspiciousStatusCodes` | **off** | Also count responses in `SuspiciousStatusCodes` |
| `SuspiciousStatusCodes` | `401, 403, 404` | Status codes that count when enabled |

The default `InMemoryIpBanStore` keeps state per process and is bounded (10,000 addresses, idle entries pruned); past
that point it fails open rather than growing without limit. Behind several instances, register your own `IIpBanStore`
so a ban applies everywhere:

```csharp
public sealed class RedisBanStore(IConnectionMultiplexer redis) : IIpBanStore
{
    public bool IsBanned(IPAddress ipAddress) => /* GET swc:ban:{ip} */;
    public bool RecordSuspiciousHit(IPAddress ipAddress, int threshold, TimeSpan window, TimeSpan banDuration) => /* INCR + EXPIRE + SET */;
    public void Ban(IPAddress ipAddress, TimeSpan duration) => /* SET swc:ban:{ip} EX duration */;
    public bool Unban(IPAddress ipAddress) => /* DEL */;
}

builder.Services.AddSingleton<IIpBanStore, RedisBanStore>();
```

## Events, metrics and validation

`IBlockedRequestSink` receives one event per blocked request, including whether the client was a browser:

```csharp
public sealed class AttackAlertSink(ILogger<AttackAlertSink> logger) : IBlockedRequestSink
{
    public void OnBlockedRequest(BlockedRequestEvent blocked)
    {
        if (blocked.Reason != BlockReason.AutoBan)
        {
            return;
        }

        logger.LogWarning(
            "Auto-banned {Ip} ({Country}) after repeated {Method} {Path} (browser: {Browser})",
            blocked.IpAddress, blocked.CountryCode, blocked.Method, blocked.Path, blocked.IsBrowserRequest);
    }
}

builder.Services.AddBlockedRequestSink<AttackAlertSink>();
```

The default logging sink stays registered. A sink that throws is isolated and counted; the blocked response is never
affected by telemetry.

| Instrument (`SafeWebCore.RequestBlocking`) | Type | Tags |
| --- | --- | --- |
| `safewebcore.blocked_requests_total` | Counter | `reason`, `country` |
| `safewebcore.auto_bans_total` | Counter | — |
| `safewebcore.blocked_request_sink_failures_total` | Counter | — |

Configuration is validated at startup with messages that name the fix, for example:

```text
BlockedIpRanges contains '203.0.113.0', which is not a CIDR range.
Fix: use network/prefix notation such as 203.0.113.0/24 or 2001:db8::/32.
```

## Configuration binding

```json
{
  "SafeWebCore": {
    "RequestBlocking": {
      "StatusCode": 403,
      "UseHtmlPageForBrowsers": true,
      "HtmlPageBody": null,
      "CountryHeaderName": "CF-IPCountry",
      "ClientIpHeaderName": "CF-Connecting-IP",
      "TrustedProxyIpRanges": [ "173.245.48.0/20", "103.21.244.0/22" ],
      "AllowedCountries": [ "NL" ],
      "BlockedUserAgentTokens": [ "sqlmap", "nikto", "masscan" ],
      "BlockedPathPatterns": [ "/wp-admin*", "*.php" ],
      "ExcludedPaths": [ "/health" ],
      "AutoBan": {
        "Enabled": true,
        "Threshold": 20,
        "Window": "00:05:00",
        "BanDuration": "01:00:00",
        "CountSuspiciousStatusCodes": true
      }
    }
  }
}
```

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(builder.Configuration);
```

`HtmlPageBody` can stay `null` in configuration: `UseHtmlPageForBrowsers = true` then serves the built-in page. A page
from a file is a code-level call, because a file path is deployment-specific:

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(builder.Configuration);
builder.Services.Configure<RequestBlockingOptions>(o =>
    o.UseBlockedHtmlPageFromFile(Path.Combine(builder.Environment.ContentRootPath, "blocked.html")));
```

## A complete example

A Dutch site that must stay reachable from the Netherlands, keeps its health probe open, gives visitors a page and
gives API clients a status code, and logs escalations:

```csharp
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Extensions;
using SafeWebCore.RequestBlocking.Options;

var builder = WebApplication.CreateBuilder(args);

// 1. Make the client address trustworthy before anything else looks at it.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // .NET 10: KnownIPNetworks takes a System.Net.IPNetwork; KnownNetworks is obsolete.
    o.KnownIPNetworks.Add(new IPNetwork(IPAddress.Parse("10.0.0.0"), 8));
});

// 2. The blocking rules.
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.UseCountryHeader("CF-IPCountry", "173.245.48.0/20", "103.21.244.0/22");
    o.UseClientIpHeader("CF-Connecting-IP", "173.245.48.0/20", "103.21.244.0/22");

    o.AllowOnlyNetherlands();
    o.ExcludePaths("/health");
    o.BlockUserAgentTokens("sqlmap", "nikto", "masscan", "zgrab", "nuclei");
    o.BlockPaths("/wp-admin*", "/xmlrpc.php", "*.php");

    // People get a page, machines get the status code.
    o.UseBlockedHtmlPageFromFile(Path.Combine(builder.Environment.ContentRootPath, "blocked.html"));
    o.ResponseBody = "Access denied ({reason}). Reference: {requestId}.";
    o.EmitBlockReasonHeader = args.Contains("--debug-blocking");

    o.AutoBan.Enabled = true;
    o.AutoBan.Threshold = 20;
    o.AutoBan.BanDuration = TimeSpan.FromHours(1);
    o.AutoBan.CountSuspiciousStatusCodes = true;
});

builder.Services.AddBlockedRequestSink<SecurityLogSink>();

var app = builder.Build();

app.UseForwardedHeaders();          // first
app.UseSafeWebCoreRequestBlocking(); // then the rules

app.MapGet("/", () => Results.Content("<h1>Welkom</h1>", "text/html"));
app.MapGet("/api/products", () => Results.Ok(new[] { "fiets", "kaas" }));
app.MapGet("/health", () => Results.Ok("ok"));

app.Run();

public sealed class SecurityLogSink(ILogger<SecurityLogSink> logger) : IBlockedRequestSink
{
    public void OnBlockedRequest(BlockedRequestEvent blocked)
    {
        if (blocked.Reason == BlockReason.AutoBan || blocked.IsBrowserRequest)
        {
            logger.LogWarning(
                "Blocked {Ip} ({Country}) on {Path}: {Reason}",
                blocked.IpAddress, blocked.CountryCode, blocked.Path, blocked.Reason);
        }
    }
}
```

`blocked.html` next to the project file is a normal page; these placeholders are optional:

```html
<!DOCTYPE html>
<html lang="nl">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="robots" content="noindex">
  <title>Geen toegang</title>
  <style>body { font-family: system-ui, sans-serif; max-width: 34rem; margin: 4rem auto; padding: 0 1rem; }</style>
</head>
<body>
  <h1>Geen toegang</h1>
  <p>Deze site is alleen bereikbaar vanuit Nederland. Gebruikt u een VPN of een buitenlands netwerk, schakel die dan uit.</p>
  <p>Vragen? Mail <a href="mailto:info@example.nl">info@example.nl</a> en vermeld referentie <code>{requestId}</code>.</p>
</body>
</html>
```

What each client sees:

| Client | Command | Result |
| --- | --- | --- |
| Browser in the Netherlands | open the site | `200`, the real page |
| Browser from the US | open the site | `403`, `blocked.html` |
| API from the US | `curl -H "Accept: application/json" https://www.example.nl/api/products` | `403`, empty body |
| Scanner | `curl -A "sqlmap/1.7" https://www.example.nl/` | `403`, plain-text body |
| Health probe | `curl https://www.example.nl/health` | `200` |

## Combining with fraud detection: a verdict becomes a ban

`SafeWebCore.FraudDetection` recommends `BlockRequest`; on its own that recommendation has no effect. The companion
package `SafeWebCore.FraudDetection.RequestBlocking` closes that gap with one sink and one registration:

```csharp
builder.Services.AddSafeWebCoreFraudDetection(o =>
{
    o.EnableGeoCulturalConsistency = true;
    o.GeoCulturalConsistency.ExpectedCountries = [ "NL" ];
});

builder.Services.AddFraudBanBridge(o =>
{
    o.BanDuration = TimeSpan.FromMinutes(30);
    o.MinimumRiskLevel = RiskLevel.High;   // optional extra trigger
});

app.UseSafeWebCoreRequestBlocking();
```

| Trigger | Default | Meaning |
| --- | --- | --- |
| `BanOnBlockRequest` | on | The detector recommended `BlockRequest` |
| `MinimumRiskLevel` | off | The report's risk reaches this `RiskLevel` or higher |
| `BanDetectedScanners` | on | The pen-test/scanner heuristics fired |
| `MinimumSuspicionScore` | off | The suspicion score reaches your threshold |
| `SkipAuthorizedPenTests` | on | Never ban an authorized pen test or a bypassed detection |

The address is taken from the event fingerprint when the sink receives one, otherwise from the current request, so
`UseForwardedHeaders()` must run first behind a proxy. Every ban is logged as a warning (`FraudBan`, EventId 4001) with
the IP, reason, score, risk and duration; the next request is rejected with `BlockReason.AutoBan`. The bridge pulls in
the blocking services but never enables `SafeWebCore.FraudDetection` itself — that stays your explicit choice, and the
default detector options require configuration (for example the pen-test e-mail recipients).

`examples/RequestBlockingDemo` runs the whole chain: an `OWASP ZAP` request produces `IsPenTestScannerDetected`, the
bridge bans the address, the next request is a `403` with `X-SafeWebCore-Blocked: AutoBan`, and `/demo/unban` releases
it again.

### One ban list for the whole cluster (Redis)

The default `InMemoryIpBanStore` is per process, so every instance and every site learns about an attacker on its own.
`SafeWebCore.RequestBlocking.Redis` moves the store into Redis and gives the cluster one shared decision:

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.AllowOnlyNetherlands();
    o.AutoBan.Enabled = true;
    o.AutoBan.Threshold = 10;
});

builder.Services.AddSafeWebCoreRequestBlockingRedisStore("redis.internal:6379,abortConnect=false");
```

| Time | Site A | Site B | Redis |
| --- | --- | --- | --- |
| T+0 | scanner is blocked | — | `hits:{ip}` = 1 |
| T+30s | ten hits reached | — | `ban:{ip}` (1 hour), hits deleted |
| T+31s | `403`, reason `AutoBan` | **`403`, reason `AutoBan`** | `ban:{ip}` exists |

Both keys carry a TTL and the counter is incremented with `INCR` + `PEXPIRE` in one Lua script, so instances cannot
create a counter without an expiry. Every site must use the same `KeyPrefix` and `Database`; a per-environment prefix
(`safewebcore:blocking:staging:`) keeps staging bans out of production. `LocalCacheDuration` (two seconds by default)
decides how quickly a ban from another site is seen; `FailOpen` (default `true`) keeps the site serving when Redis is
unreachable, with one throttled warning instead of an exception per request.

## Limits, and the order to work in

- **The edge first.** Country and ASN rules in Cloudflare, Azure Front Door or your hoster's firewall stop traffic
  before it reaches your process; this package protects what still arrives. Do both, and lock the origin to the
  provider's ranges so a WAF in front is not bypassed by hitting the server directly.
- **Geo-IP is an approximation.** VPNs, CGNAT and mobile carriers put real Dutch visitors abroad and attackers in
  Amsterdam. Start with `BlockCountries` plus path and user-agent rules, watch what the sinks report, and move to
  `AllowOnlyCountries` when the logs say it is safe.
- **Never lock yourself out.** Put your office, VPN, monitoring and payment providers on `AllowIpAddresses` /
  `AllowIpRanges`, exclude `/health`, keep `BlockUnknownCountry = false` at first, and deploy to staging before
  production.
- **Per-process state.** The default ban store is in-memory; with several instances, register your own `IIpBanStore`.
- **Blocking is not a fix.** If an endpoint is being probed for a vulnerability, patch it as well; a blocked request is
  a delay, not a patch.

A rollout that survives review:

1. Register the package with `EmitBlockReasonHeader = true` and no blocking rules; confirm nothing changes.
2. Add the scanner rules (`BlockUserAgentTokens`, `BlockPaths`) and watch `safewebcore.blocked_requests_total`.
3. Add the edge country header and the trusted proxy ranges; confirm the resolved country in the sink.
4. Enable `BlockCountries` for the sources in the logs, then `AllowOnlyCountries` if the business agrees.
5. Turn on the auto-ban, and the browser page once the wording is approved.
