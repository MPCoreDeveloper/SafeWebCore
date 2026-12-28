# Recipe: blocking an active attack (for example from the USA)

A practical incident playbook for the situation "attacks are suddenly coming from country X at our Dutch
sites". Work top-down: the edge first, the application second. Every step is additive and reversible.

> The examples use the United States as the source country. Replace the codes with whatever your logs show —
> `US`, `SG`, `BR`, or a specific hosting provider's ranges.

---

## 0. Read the traffic before you block anything

You need three facts to block the right thing and not your customers:

1. **Which addresses** — `RemoteIpAddress`, or the client address your proxy forwards.
2. **Which paths and user agents** — is it `/wp-login.php`, `/xmlrpc.php`, `*.php`, an API endpoint, or
   everything at once?
3. **Whether real users live there** — do you actually have customers in that country? A VPN or a corporate
   proxy can make a Dutch visitor look American.

If Azure App Service, IIS, YARP, Nginx or Cloudflare sits in front of the app, `RemoteIpAddress` is the proxy,
not the attacker. Fix that first (step 2), or every rule below blocks the wrong address.

```bash
# What does the app see today? (IIS/Azure sit in front: check X-Forwarded-For output)
curl -s -o /dev/null -D - https://www.example.nl/ | Select-String -Pattern 'HTTP/|X-'
```

---

## 1. Block at the edge first (minutes, no deploy)

An edge rule rejects the request before it reaches your process, your logs and your database. Use it for the
bulk, and keep the application rules as depth for the traffic that still arrives (leaked origin IP, direct
to-app hits, a second network path).

**Cloudflare — WAF → Custom rules**

```
# Deny a country (expression)
(ip.geoip.country eq "US")

# Or allow only your market and challenge everything else
(not ip.geoip.country in {"NL" "BE" "LU"})

# Block a hosting/ASN instead of a country (bot traffic usually lives here)
(ip.geoip.asnum in {16509 14618 9009})
```

Actions: `Block`, or `Managed Challenge` when you are unsure whether real users are affected — a challenge
keeps visitors and stops scripts.

**Also lock the origin.** A WAF in front is useless while the origin IP answers directly: restrict the origin
firewall to the provider's published ranges (Cloudflare publishes them at `cloudflare.com/ips`), or use an
authenticated origin pull / tunnel.

**Azure Front Door / App Gateway**: WAF policy → custom rule with a `GeoMatch` condition.
**IIS**: `ipSecurity`/`Dynamic IP Restrictions` module, or the hosting panel's firewall.

---

## 2. Make sure the app sees the real client address

Only do this once; it is a prerequisite for every application rule.

```csharp
// Azure App Service, IIS, YARP, Nginx in front of Kestrel
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // .NET 10: KnownIPNetworks (System.Net.IPNetwork); KnownNetworks is obsolete.
    o.KnownIPNetworks.Add(new IPNetwork(IPAddress.Parse("10.0.0.0"), 8));
});

var app = builder.Build();
app.UseForwardedHeaders();                    // FIRST
app.UseSafeWebCoreRequestBlocking();          // then the blocking rules
```

`UseForwardedHeaders()` only trusts known proxies, so a client cannot set its own address. If you prefer to
read the header yourself, `SafeWebCore.RequestBlocking` does that too — but only from `TrustedProxyIpRanges`,
and the startup validator refuses a header without them:

```csharp
o.UseClientIpHeader("CF-Connecting-IP", "173.245.48.0/20", "103.21.244.0/22");
```

---

## 3. Block in the application (one line per rule)

```bash
dotnet add package SafeWebCore.RequestBlocking
```

### Netherlands only, with the country coming from the edge

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    // The country header is only believed when the request comes from a Cloudflare range.
    o.UseCountryHeader("CF-IPCountry", "173.245.48.0/20", "103.21.244.0/22");

    o.AllowOnlyNetherlands();          // or AllowOnlyBenelux() / AllowOnlyEuropeanUnion()
    o.ExcludePaths("/health", "/healthz");
    o.BlockUserAgentTokens("sqlmap", "nikto", "masscan", "zgrab", "nuclei");
    o.BlockPaths("/wp-admin*", "/xmlrpc.php", "*.php");

    o.AutoBan.Enabled = true;          // repeat offenders stop costing a rule evaluation
    o.AutoBan.Threshold = 20;
    o.AutoBan.BanDuration = TimeSpan.FromHours(1);
});
```

### Deny-list instead of allow-list

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.BlockCountries("US");                    // add more as the logs show them
    o.BlockIpRanges("203.0.113.0/24");         // the exact network from your logs
    o.BlockUserAgentTokens("python-requests", "Go-http-client");
});
```

A deny-list keeps legitimate traffic from other countries working and is the safer first step when you are
not sure whether foreign visitors are customers. Switch to `AllowOnlyCountries` once you know they are not.

### Country from your own geo-IP provider

```csharp
public sealed class MaxMindCountryResolver(IGeoIpService geo) : IClientCountryResolver
{
    public string? GetCountryCode(IPAddress ip) => geo.GetCountryCode(ip.ToString());
}

builder.Services.AddSafeWebCoreRequestBlocking(o => o.AllowOnlyNetherlands());
builder.Services.AddSafeWebCoreRequestBlockingCountryResolver<MaxMindCountryResolver>();
```

### What the blocked client sees: a page for people, a status code for machines

A visitor who gets a bare `403` thinks the site is broken; an API client must not receive HTML it cannot parse.
One rule set serves both — the response shape follows the client:

```csharp
o.UseBlockedHtmlPage(
    "Geen toegang",
    "Deze site is alleen bereikbaar vanuit Nederland. Gebruikt u een VPN of een buitenlands netwerk, schakel die dan uit.",
    "mailto:info@example.nl");

// alternatives
// o.UseHtmlPageForBrowsers = true;                      // the built-in page
// o.HtmlPageBody = "<h1>Blocked</h1><p>{requestId}</p>"; // your own markup
// o.UseBlockedHtmlPageFromFile("blocked.html");          // read once at startup
```

| Client | Detection | Receives |
|--------|-----------|----------|
| Browser page load | `Accept: text/html`, `Sec-Fetch-Mode: navigate` | `403` + the HTML page |
| `fetch()`/XHR from that page | `Sec-Fetch-Mode: cors` or `X-Requested-With` | `403`, no body |
| API client | `Accept: application/json` | `403`, no body |
| curl / SDK / health probe | no `Accept` header | `403`, no body |

Add `o.ResponseBody = "Access denied ({reason}). Reference: {requestId}.";` if you also want a body for machines. The
page accepts `{reason}`, `{statusCode}`, `{requestId}`, `{ipAddress}`, `{country}` and `{path}`; values are HTML-encoded
and the page is sent with `Cache-Control: no-store`.

### One ban list for all your sites (Redis)

With several sites or several instances, the default per-process store means every site has to detect the attacker
itself. `SafeWebCore.RequestBlocking.Redis` moves the store into Redis, so site B rejects an address that site A banned:

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.AllowOnlyNetherlands();
    o.AutoBan.Enabled = true;
    o.AutoBan.Threshold = 10;
});

// Same prefix and database on every site; the connection string is enough.
builder.Services.AddSafeWebCoreRequestBlockingRedisStore("redis.internal:6379,abortConnect=false");
```

The auto-ban hit counter is shared too, so noise against site A counts towards the threshold on site B. A two-second
local cache keeps the per-request path off Redis; a ban from another site is visible within that window. `FailOpen`
(default `true`) means an unreachable Redis never takes your site down — it logs one warning per 30 seconds instead.

```bash
# What is currently banned across the cluster?
redis-cli --scan --pattern 'safewebcore:blocking:ban:*' | head
```

### Never lock yourself out

Before you enable an allow-list:

1. Put your office, VPN, monitoring and payment-provider addresses on the bypass list:
   `o.AllowIpAddresses("192.0.2.10"); o.AllowIpRanges("192.0.2.0/28");`
2. Exclude the probes and webhooks that must always answer: `o.ExcludePaths("/health")`, and
   `[SkipRequestBlocking]` on a partner webhook endpoint.
3. Keep `BlockUnknownCountry = false` (the default) so a geo-IP miss does not lock out a real visitor.
4. Deploy to staging first and watch `safewebcore.blocked_requests_total` per reason and country.

---

## 4. Alert on what happens

```csharp
public sealed class AttackAlertSink(IHttpClientFactory clients, ILogger<AttackAlertSink> logger) : IBlockedRequestSink
{
    public void OnBlockedRequest(BlockedRequestEvent blocked)
    {
        // Auto-ban escalations are the interesting ones; plain 403s are the symptom.
        if (blocked.Reason != BlockReason.AutoBan)
        {
            return;
        }

        logger.LogWarning("Auto-banned {Ip} ({Country}) after repeated {Method} {Path}",
            blocked.IpAddress, blocked.CountryCode, blocked.Method, blocked.Path);
    }
}

builder.Services.AddBlockedRequestSink<AttackAlertSink>();
```

OpenTelemetry / Prometheus: meter `SafeWebCore.RequestBlocking`,
counters `safewebcore.blocked_requests_total` (`reason`, `country`), `safewebcore.auto_bans_total`.

---

## 5. Verify

```bash
# Blocked (a US address via a probe, or your own IP added to BlockedIpAddresses)
curl -i https://www.example.nl/

# Expected: HTTP/1.1 403 and, with EmitBlockReasonHeader = true:
#   X-SafeWebCore-Blocked: Country

# The browser shape: HTML page
curl -s -D - -o page.html -H "Accept: text/html" https://www.example.nl/
# The API shape: empty body
curl -s -D - -o api.txt -H "Accept: application/json" https://www.example.nl/api/products

# Allowed path stays reachable
curl -i https://www.example.nl/health
```

Staging tip: set `EmitBlockReasonHeader = true` while rolling out, then turn it off — a blocked attacker does
not need to learn which rule fired.

---

## 6. Decide, then tighten

| Situation | Use |
|-----------|-----|
| Volume attack from one country, no customers there | Edge country block **and** `AllowOnlyNetherlands()` / `BlockCountries` |
| Scanner noise on `/wp-admin`, `*.php`, `/xmlrpc.php` | `BlockPaths` + `BlockUserAgentTokens` + auto-ban |
| One hosting provider or botnet range | `BlockIpRanges` (ASN at the edge) |
| Real visitors in the source country | Managed challenge at the edge, deny only the networks/paths from your logs |
| Repeat offenders only | `AutoBan.Enabled = true`, keep the country rules off |
| You already run `SafeWebCore.FraudDetection` | Add `SafeWebCore.FraudDetection.RequestBlocking` (`AddFraudBanBridge()`) so a `BlockRequest` verdict or a scanner signal bans the address in the same `IIpBanStore` |

---

## Why not only the application?

Application rules cost a request that already reached Kestrel (TLS, headers, routing, logging). An edge rule
costs nothing in your process. Do both:

- **Edge** for volume and for the origin lockdown.
- **Application** for what slips past the edge, for apps without a WAF, and for behaviour (paths, user agents,
  repeat offenders) that the edge does not know about.

And remember the limits: geo-IP is an approximation (VPNs, CGNAT, mobile carriers), a country block is a
business decision, and blocking is not a fix for a vulnerability — patch the endpoint that is being probed as
well.
