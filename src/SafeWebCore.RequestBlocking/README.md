# SafeWebCore.RequestBlocking

Optional request-blocking module for `SafeWebCore`.

**Current version:** 1.0.0

Blocks attacker traffic **before your endpoints run**, with one-liners for the cases that matter during an
incident: "Netherlands only", a country deny-list, IP addresses, CIDR ranges, scanner user agents and
attack paths — plus an opt-in auto-ban for repeat offenders.

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(o => o.AllowOnlyNetherlands());

var app = builder.Build();
app.UseSafeWebCoreRequestBlocking();   // as early as possible in the pipeline
```

---

## What it adds

- 🌍 **Country allow-list or deny-list** — `AllowOnlyNetherlands()`, `AllowOnlyBenelux()`, `AllowOnlyEuropeanUnion()`,
  `AllowOnlyCountries("NL", "DE")` or `BlockCountries("US", "CN", "RU")`.
- 🎯 **IP and CIDR rules** — IPv4 and IPv6, `BlockIpAddresses(...)`, `BlockIpRanges("203.0.113.0/24")`,
  and an unconditional bypass with `AllowIpAddresses` / `AllowIpRanges`.
- 🤖 **Scanner fingerprints** — `BlockUserAgentTokens("sqlmap", "nikto", "masscan", "zgrab")`.
- 🛣️ **Path patterns** — `BlockPaths("/wp-admin*", "*.php", "/xmlrpc.php")` with `*` and `?` wildcards,
  plus `ExcludePaths("/health")` for probes that must always work.
- 🔁 **Auto-ban (opt-in)** — after N suspicious requests within a window, the address is banned for a duration.
  Replace `IIpBanStore` to share bans across instances.
- 🧑‍💻 **A page for people, a status code for machines** — `UseBlockedHtmlPage(...)` serves a self-contained page to
  browsers while API calls and scripts keep receiving only the status code (or a plain-text body).
- 🔒 **Spoof-proof header trust** — `CF-IPCountry` / `X-Forwarded-For` are only read when the request arrives
  from your configured `TrustedProxyIpRanges`.
- 📣 **Events, metrics, validation** — `IBlockedRequestSink` for SIEM/mail/webhooks, `System.Diagnostics.Metrics`
  counters, and fail-fast startup validation with actionable messages.
- ✅ **Additive** — a separate package; nothing in `SafeWebCore` or the other companion packages changes.

---

## Install

```bash
dotnet add package SafeWebCore.RequestBlocking
```

Targets `net10.0` and `net11.0`.

---

## Quick start: Netherlands only

```csharp
using SafeWebCore.RequestBlocking.Extensions;
using SafeWebCore.RequestBlocking.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    // Resolve the country from your edge header (Cloudflare example) — only trusted from these ranges.
    o.UseCountryHeader("CF-IPCountry", "173.245.48.0/20", "103.21.244.0/22");

    o.AllowOnlyNetherlands();
    o.BlockIpRanges("203.0.113.0/24");
    o.BlockUserAgentTokens("sqlmap", "nikto", "masscan");
    o.BlockPaths("/wp-admin*", "/xmlrpc.php", "*.php");

    // People get a page; API calls still get only the status code.
    o.UseBlockedHtmlPage("Geen toegang", "Deze site is alleen bereikbaar vanuit Nederland.", "mailto:info@example.nl");

    o.AutoBan.Enabled = true;
});

var app = builder.Build();

app.UseSafeWebCoreRequestBlocking();   // before routing/endpoints
app.MapGet("/", () => "Hello, secure world!");

app.Run();
```

No edge header and no geo-IP provider? Implement `IClientCountryResolver` and register it:

```csharp
builder.Services.AddSafeWebCoreRequestBlockingCountryResolver<MyGeoIpResolver>();
```

---

## Decision order

First match wins, so an explicit allow always beats a block:

1. `ExcludedPaths` (for example `/health`)
2. `AllowedIpAddresses` / `AllowedIpRanges` — unconditional bypass
3. An active auto-ban
4. `BlockedIpAddresses`, then `BlockedIpRanges`
5. `BlockedUserAgentTokens`
6. `BlockedPathPatterns`
7. Country rules: `AllowedCountries` (allow-list), then `BlockedCountries` (deny-list)

A request whose country cannot be resolved is **allowed** by default; set `BlockUnknownCountry = true`
to reject it while `AllowedCountries` is used.

---

## What a blocked client receives

| Client | Signal | Response |
|--------|--------|----------|
| Browser page load | `Accept: text/html`, `Sec-Fetch-Mode: navigate` | `StatusCode` + HTML page when `UseHtmlPageForBrowsers` is on |
| API call / script | `Accept: application/json`, `Sec-Fetch-Mode: cors`, `X-Requested-With` | `StatusCode` only (or `ResponseBody` when set) |
| No `Accept` header | curl, an SDK, most health probes | `StatusCode` only |

```csharp
o.UseBlockedHtmlPage("Geen toegang", "Deze site is alleen bereikbaar vanuit Nederland.", "mailto:info@example.nl");
// or
o.UseHtmlPageForBrowsers = true;                             // the built-in page
o.HtmlPageBody = "<h1>Blocked</h1><p>{requestId}</p>";       // your own markup
o.UseBlockedHtmlPageFromFile("blocked.html");                // read once at startup
```

Placeholders in the page and the plain-text `ResponseBody`: `{reason}`, `{statusCode}`, `{requestId}`,
`{ipAddress}`, `{country}`, `{path}`. Values are HTML-encoded in the page, and the page is sent with
`Cache-Control: no-store`.

`StatusCode` is the same for every client — only the body differs. Verified behavior:

```text
curl -H "Accept: text/html"       https://www.example.nl/         -> 403 + HTML page
curl -H "Accept: application/json" https://www.example.nl/api/x   -> 403 + empty body
curl                               https://www.example.nl/         -> 403 + empty body
```

---

## Options

| Option | Default | Purpose |
|--------|---------|---------|
| `Enabled` | `true` | Keep the registration but disable the rules (for example outside production) |
| `AllowedCountries` / `BlockedCountries` | empty | ISO 3166-1 alpha-2 country rules |
| `BlockUnknownCountry` | `false` | Reject requests whose country is unknown when an allow-list is used |
| `AllowedIpAddresses` / `AllowedIpRanges` | empty | Unconditional bypass (office, monitoring, partners) |
| `BlockedIpAddresses` / `BlockedIpRanges` | empty | Addresses and CIDR ranges to reject |
| `BlockedUserAgentTokens` | empty | Case-insensitive user-agent fragments |
| `BlockedPathPatterns` | empty | Wildcard path patterns (`*`, `?`) |
| `ExcludedPaths` | empty | Path prefixes that are never blocked |
| `CountryHeaderName` | empty | Edge header with the country (`CF-IPCountry`) |
| `ClientIpHeaderName` | empty | Edge header with the original client IP (`CF-Connecting-IP`) |
| `TrustedProxyIpRanges` | empty | Ranges from which the two headers above are believed |
| `StatusCode` | `403` | Response status for a blocked request |
| `ResponseBody` | `null` | Optional plain-text body (placeholders allowed) |
| `UseHtmlPageForBrowsers` | `false` | Serve a page to browsers; machines keep only the status code |
| `HtmlPageBody` | `null` | The page to serve; `null` means the built-in page |
| `HtmlContentType` | `text/html; charset=utf-8` | Content type of the page |
| `EmitBlockReasonHeader` | `false` | Adds `X-SafeWebCore-Blocked: <reason>` |
| `LogBlockedRequests` | `true` | Dispatch blocked requests to the sinks |
| `AutoBan.Enabled` | `false` | Escalate repeat offenders to an address ban |
| `AutoBan.Threshold` | `10` | Suspicious requests within the window that trigger a ban |
| `AutoBan.Window` | `00:05:00` | Sliding window for the counter |
| `AutoBan.BanDuration` | `00:30:00` | How long an address stays banned |
| `AutoBan.CountBlockedRequests` | `true` | Count blocked requests as hits |
| `AutoBan.CountSuspiciousStatusCodes` | `false` | Also count responses in `SuspiciousStatusCodes` |
| `AutoBan.SuspiciousStatusCodes` | `401, 403, 404` | Status codes that count when enabled |

---

## Configuration binding

```json
{
  "SafeWebCore": {
    "RequestBlocking": {
      "CountryHeaderName": "CF-IPCountry",
      "UseHtmlPageForBrowsers": true,
      "TrustedProxyIpRanges": [ "173.245.48.0/20" ],
      "AllowedCountries": [ "NL" ],
      "BlockedCountries": [ "US", "CN", "RU" ],
      "BlockedIpRanges": [ "203.0.113.0/24" ],
      "BlockedUserAgentTokens": [ "sqlmap", "nikto" ],
      "BlockedPathPatterns": [ "/wp-admin*", "*.php" ],
      "ExcludedPaths": [ "/health" ],
      "AutoBan": { "Enabled": true, "Threshold": 20, "Window": "00:10:00", "BanDuration": "00:60:00" }
    }
  }
}
```

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(builder.Configuration);
```

---

## Reacting to blocked requests

```csharp
public sealed class SecurityAlertSink(HttpClient http) : IBlockedRequestSink
{
    public void OnBlockedRequest(BlockedRequestEvent e) =>
        http.PostAsJsonAsync("https://siem.example.com/blocked", e);
}

builder.Services.AddSafeWebCoreRequestBlocking(o => o.AllowOnlyNetherlands());
builder.Services.AddBlockedRequestSink<SecurityAlertSink>();
```

The default logging sink stays active. A sink that throws is isolated: the failure is counted in
`safewebcore.blocked_request_sink_failures_total` and the blocked response is unaffected.

Metrics (`System.Diagnostics.Metrics`, meter `SafeWebCore.RequestBlocking`):

| Instrument | Type | Tags |
|------------|------|------|
| `safewebcore.blocked_requests_total` | Counter | `reason`, `country` |
| `safewebcore.auto_bans_total` | Counter | — |
| `safewebcore.blocked_request_sink_failures_total` | Counter | — |

---

## Notes

- **Defence in depth, not a replacement for an edge WAF.** Country and ASN blocking at the edge
  (Cloudflare, Azure Front Door, your hoster) stops traffic before it reaches your process; this module
  protects the application when traffic does arrive — a different network path, a leaked origin IP, or no
  edge at all.
- **Forwarded headers must be trustworthy.** Use `app.UseForwardedHeaders()` before
  `UseSafeWebCoreRequestBlocking()`, or configure `ClientIpHeaderName` **with** `TrustedProxyIpRanges`. The
  validator refuses a header without trusted proxies, because header trust without a proxy check is spoofable.
- **Per-process state.** The default `InMemoryIpBanStore` keeps counters and bans in memory. With multiple
  instances, register your own `IIpBanStore` (Redis, distributed cache, your WAF).
- **Blocked events carry metadata only.** No body, query string or headers beyond the user agent.
- **The page is optional and browser-only.** Without `UseHtmlPageForBrowsers` every blocked client receives the status
  code alone, which is what an API expects; with it, only `Accept: text/html` navigations receive HTML. The built-in
  page is self-contained on purpose: a blocked request cannot rely on your site's CSS, fonts or scripts.

See [`docs/recipes/block-attackers.md`](https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/recipes/block-attackers.md)
for an incident playbook.
