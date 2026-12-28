# 🛡️ SafeWebCore

[![NuGet](https://img.shields.io/nuget/v/SafeWebCore.svg?logo=nuget)](https://www.nuget.org/packages/SafeWebCore)
[![NuGet Downloads](https://img.shields.io/nuget/dt/SafeWebCore.svg?logo=nuget)](https://www.nuget.org/packages/SafeWebCore)
[![.NET 10 & 11](https://img.shields.io/badge/.NET-10%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![securityheaders.com](https://img.shields.io/badge/securityheaders.com-A%2B-brightgreen)](https://securityheaders.com)
[![CSP](https://img.shields.io/badge/CSP-Level%203%20%2B%20Level%204-blue?logo=w3c)](https://www.w3.org/TR/CSP3/)
[![Sponsor](https://img.shields.io/badge/Sponsor-❤-ea4aaa?logo=githubsponsors)](https://github.com/sponsors/MPCoreDeveloper)

**SafeWebCore** is a lightweight, high-performance **.NET 10 and .NET 11** middleware library that adds security headers to your ASP.NET Core applications. It targets an **A+ rating** on [securityheaders.com](https://securityheaders.com) out of the box — zero configuration required.

**Current version:** 1.12.0

---

## ✨ Features

- 🔒 **A+ in one line** — `AddNetSecureHeadersStrictAPlus()` configures the strictest security headers instantly
- 🧭 **App-profile presets** — ready-made profiles for API, MVC, Blazor, and SPA reverse-proxy apps
- 🛠️ **Fully custom** — `AddNetSecureHeaders(opts => { ... })` gives you complete control over every header
- ⚙️ **Configuration binding** — `AddNetSecureHeadersFromConfiguration(...)` binds `NetSecureHeadersOptions` directly from configuration
- 🌦️ **Environment-aware rollout** — opt-in helpers can default CSP to report-only outside production for safer rollout
- 🧩 **Nonce-based CSP** — per-request cryptographic nonces for `script-src` and `style-src`
- 🧷 **Razor nonce TagHelpers** — auto-inject nonce attributes on `<script>` and `<style>` when available
- 🛣️ **Path-based policies** — apply different security profiles per route prefix with longest-prefix matching
- 🎯 **Endpoint metadata overrides** — skip headers or force CSP report-only per endpoint
- 🧪 **Startup configuration validation** — invalid combinations fail fast during startup
- 📝 **CSP Report-Only support** — ship policies safely before enforcing
- 🧱 **Typed policy builders** — strongly typed builders for `Referrer-Policy`, `Permissions-Policy`, and COEP/COOP/CORP values
- 🧰 **Optional additional headers** — opt-in support for `Origin-Agent-Cluster`, `X-Robots-Tag`, and `Clear-Site-Data`
- 📋 **Full CSP Level 3** (W3C Recommendation) — all directives including `worker-src`, `manifest-src`, `frame-src`, `script-src-elem/attr`, `style-src-elem/attr`, `report-to`, nonce/hash support, `strict-dynamic`
- 🔮 **CSP Level 4 ready** — Trusted Types (`require-trusted-types-for`, `trusted-types`), `fenced-frame-src` (Privacy Sandbox)
- 🎯 **Fluent CSP Builder** — type-safe, chainable API with full XML documentation for every directive
- ⚡ **Zero-allocation nonce generation** — `stackalloc` + `RandomNumberGenerator` on the hot path, plus `TryWriteNonce(Span<char>)` for fully heap-free scenarios
- 🔍 **`HttpContext.GetCspNonce()`** — discoverable extension method to retrieve the per-request nonce
- 🛑 **Server header removal** — hides server technology from attackers
- 🔌 **Extensible** — add custom `IHeaderPolicy` implementations for any header
- 📊 **CSP violation reporting** — built-in middleware for `/csp-report` endpoint using Reporting API v1
- 🔍 **Diagnostics preview** — `MapSafeWebCoreDiagnostics(...)` for an opt-in JSON preview of effective headers, path-policy resolution, and CSP mode
- 🔐 **JWT authority validation** — opt-in `SafeWebCore.JwtBearer` companion module turns a broken JWT authority into a fail-fast startup error or a loud Error log (solves [dotnet/aspnetcore#67991](https://github.com/dotnet/aspnetcore/issues/67991), reported by Stephan van Rooij), plus optional token hardening

- 📈 **Opt-in metrics** — `System.Diagnostics.Metrics` counters for core middleware and fraud detection
- 🚨 **Fraud action pipeline** — `IFraudEventSink` / `FraudEvent` for reacting to fraud analysis results (logging, webhooks, custom actions)
- 📦 **Companion packages** — `SafeWebCore.RequestBlocking`, `SafeWebCore.JwtBearer`, `SafeWebCore.FraudDetection`, `SafeWebCore.FraudDetection.RequestBlocking`, `SafeWebCore.Analyzers` (preview), and `SafeWebCore.Testing` (preview)
- 🚫 **Request blocking** — `SafeWebCore.RequestBlocking` stops attacker traffic before your endpoints run: country allow/deny lists (`AllowOnlyNetherlands()`), IP/CIDR ranges, scanner user agents, wildcard attack paths and an opt-in auto-ban
- 📖 **Recipe docs** — practical integration guides under `docs/recipes/`
- ✅ **Actionable startup validation** — remediation guidance for CSP mode, path prefixes, additional headers, and reporting endpoints

### Typed builders for non-CSP headers

```csharp
using SafeWebCore.Builder;

builder.Services.AddNetSecureHeaders(opts =>
{
    opts.ReferrerPolicyValue = new ReferrerPolicyBuilder()
        .StrictOriginWhenCrossOrigin()
        .Build();

    opts.PermissionsPolicyValue = new PermissionsPolicyBuilder()
        .Disable(PermissionsFeature.Camera)
        .Disable(PermissionsFeature.Microphone)
        .AllowSelf(PermissionsFeature.Geolocation)
        .Build();

    var crossOrigin = new CrossOriginPolicyBuilder()
        .CoepRequireCorp()
        .CoopSameOrigin()
        .CorpSameOrigin()
        .Build();

    opts.CoepValue = crossOrigin.Coep;
    opts.CoopValue = crossOrigin.Coop;
    opts.CorpValue = crossOrigin.Corp;
});
```

### Optional additional headers

```csharp
builder.Services.AddNetSecureHeaders(opts =>
{
    opts.EnableOriginAgentCluster = true;
    opts.OriginAgentClusterValue = "?1";

    opts.EnableXRobotsTag = true;
    opts.XRobotsTagValue = "noindex, nofollow";

    opts.EnableClearSiteData = true;
    opts.ClearSiteDataValue = "\"cache\", \"cookies\", \"storage\"";
});
```

### CSP Compliance

| Standard | Status | Coverage |
|----------|--------|----------|
| **CSP Level 3** (W3C Recommendation) | ✅ Full | All 22 directives, nonce/hash, `strict-dynamic`, `report-to` |
| **CSP Level 4** (Emerging) | ✅ Ready | Trusted Types, `fenced-frame-src` (Privacy Sandbox) |

---

## 🆕 What's New in v1.12.0

v1.12.0 adds the Redis ban store — one decision for the whole cluster — and the documentation that goes with it.
100% backwards compatible: the core middleware and the packages shipped in 1.11.0 are unchanged.

| Improvement | Detail |
|-------------|--------|
| **`SafeWebCore.RequestBlocking.Redis` 1.0.0** | An `IIpBanStore` on Redis: bans and the auto-ban hit counter are shared by every instance **and every site**, so site B rejects an address that site A banned without detecting anything itself |
| **Atomic and bounded** | Two TTL keys per address, the counter incremented with `INCR` + `PEXPIRE` in one Lua script, and a two-second local cache that keeps the per-request path off Redis |
| **Survives a Redis outage** | `FailOpen` (default `true`) isolates Redis timeouts and connection failures with one throttled warning per 30 seconds instead of an exception per request |
| **Manual chapter 23** | The Redis store in full: key space, options, cache-versus-consistency, fail-open policy, cluster operations — plus the expanded chapter 22 on request blocking |

See the full [CHANGELOG](CHANGELOG.md) for details.


---

## 🚀 Quick Start

### 1. Install

```bash
dotnet add package SafeWebCore
```

### 2. One-line A+ setup (recommended)

```csharp
using SafeWebCore.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Adds ALL security headers with the strictest A+ configuration
builder.Services.AddNetSecureHeadersStrictAPlus();

var app = builder.Build();

app.UseNetSecureHeaders();
app.MapGet("/", () => "Hello, secure world!");

app.Run();
```

That's it! Your application now returns these headers on every response:

| Header | Value |
|--------|-------|
| `Strict-Transport-Security` | `max-age=63072000; includeSubDomains; preload` |
| `X-Frame-Options` | `DENY` |
| `X-Content-Type-Options` | `nosniff` |
| `Referrer-Policy` | `no-referrer` |
| `Permissions-Policy` | All recognized features denied (scanner-safe) |
| `Cross-Origin-Embedder-Policy` | `require-corp` |
| `Cross-Origin-Opener-Policy` | `same-origin` |
| `Cross-Origin-Resource-Policy` | `same-origin` |
| `X-DNS-Prefetch-Control` | `off` |
| `X-Permitted-Cross-Domain-Policies` | `none` |
| `Content-Security-Policy` | Nonce-based, strict-dynamic, Trusted Types |
| `Server` | _(removed)_ |
| `X-Powered-By` | _(removed)_ |

### 3. Strict A+ with customization

The preset is intentionally strict. Relax only what your app needs.
CSP directives are **space-separated** — add multiple origins in a single string:

```csharp
builder.Services.AddNetSecureHeadersStrictAPlus(opts =>
{
    // Multiple CDNs — just separate with spaces
    opts.Csp = opts.Csp with { ImgSrc = "'self' https://cdn1.example.com https://cdn2.example.com data:" };

    // Multiple directives at once using 'with { ... }'
    opts.Csp = opts.Csp with
    {
        ConnectSrc = "'self' https://api.example.com wss://ws.example.com",
        FontSrc = "'self' https://fonts.gstatic.com https://cdn.example.com"
    };

    // Non-CSP headers are simple string properties
    opts.ReferrerPolicyValue = "strict-origin-when-cross-origin";
});
```

> 💡 **Tip:** Each CSP directive is one string with space-separated sources. Use a single `with { ... }` block to change multiple directives at once.

### 4. Full manual configuration

For complete control, use `AddNetSecureHeaders` with the fluent CSP builder:

```csharp
using SafeWebCore.Builder;
using SafeWebCore.Extensions;

builder.Services.AddNetSecureHeaders(opts =>
{
    opts.EnableHsts = true;
    opts.HstsValue = "max-age=31536000; includeSubDomains";

    opts.EnableXFrameOptions = true;
    opts.XFrameOptionsValue = "SAMEORIGIN";

    opts.ReferrerPolicyValue = "strict-origin-when-cross-origin";

    // Use the fluent CSP builder
    opts.Csp = new CspBuilder()
        .DefaultSrc("'none'")
        .ScriptSrc("'nonce-{nonce}' 'strict-dynamic' https:")
        .StyleSrc("'nonce-{nonce}'")
        .ImgSrc("'self' https: data:")
        .FontSrc("'self' https://fonts.gstatic.com")
        .ConnectSrc("'self' wss://realtime.example.com")
        .FrameAncestors("'none'")
        .BaseUri("'none'")
        .FormAction("'self'")
        .UpgradeInsecureRequests()
        .Build();
});
```

---

## 🧭 v1.5 Tooling (Current Workspace)

The current workspace includes the completed `v1.5` tooling features (additive, opt-in, 100% backward compatible):

### Analyzers (`SafeWebCore.Analyzers`)

- **SWC001**: Registration without `UseNetSecureHeaders()`
- **SWC002**: Permanent `UseCspReportOnly = true`
- **SWC003**: `'unsafe-inline'` without nonce
- **SWC004**: Overly broad CSP sources

### Testing Helpers (`SafeWebCore.Testing`)

- `AssertHasSecurityHeaders()`
- `AssertHasCspEnforceMode()` / `AssertHasCspReportOnlyMode()`
- `AssertHasNonceInCsp()` / `AssertHasNoNonceInCsp()`
- Bootstrap helpers for `TestServer`

See `docs/recipes/` for practical examples.

---

## 🧭 v1.2 Milestone Progress

The following features are now implemented from the `v1.2` plan.

### CSP Report-Only mode

```csharp
builder.Services.AddNetSecureHeaders(opts =>
{
    opts.UseCspReportOnly = true;
});
```

This emits `Content-Security-Policy-Report-Only` instead of enforce-mode `Content-Security-Policy`.

### Path-based policy overrides

```csharp
builder.Services.AddNetSecureHeaders(opts =>
{
    opts.PathPolicies.Add(new PathPolicyOptions
    {
        PathPrefix = "/api",
        Options = new NetSecureHeadersOptions
        {
            ReferrerPolicyValue = "no-referrer",
            UseCspReportOnly = true
        }
    });
});
```

Path policies are matched by prefix and the longest matching prefix wins.

### Startup validation

SafeWebCore validates options during startup and fails fast for invalid configurations, for example:
- `UseCspReportOnly = true` while `EnableCsp = false`
- duplicate path prefixes (normalized)
- empty path policy prefixes

### Razor nonce TagHelpers

Register the TagHelpers in your Razor `_ViewImports.cshtml`:

```razor
@addTagHelper *, SafeWebCore
```

Then use normal tags; nonce is added automatically when available:

```html
<script>
    console.log("nonce is injected automatically");
</script>

<style>
    body { font-family: sans-serif; }
</style>
```

## 🔑 Using CSP Nonces in Razor Views

SafeWebCore generates a unique cryptographic nonce per request. Use it in your scripts and styles:

### With the `[CspNonce]` attribute

```csharp
using SafeWebCore.Attributes;

[CspNonce]
public class HomeController : Controller
{
    public IActionResult Index() => View();
}
```

```html
<!-- In your Razor view -->
<script nonce="@ViewData["CspNonce"]">
    console.log("This script is allowed by CSP");
</script>

<style nonce="@ViewData["CspNonce"]">
    body { font-family: sans-serif; }
</style>
```

### Direct access via `GetCspNonce()` extension *(v1.1.0+)*

```csharp
using SafeWebCore.Extensions;

// In Minimal API
app.MapGet("/page", (HttpContext ctx) =>
{
    var nonce = ctx.GetCspNonce();
    return Results.Content(
        $"<script nonce=\"{nonce}\">console.log('nonce ok');</script>",
        "text/html");
});

// In a controller action
public IActionResult Index()
{
    ViewData["CspNonce"] = HttpContext.GetCspNonce();
    return View();
}
```

---

## ⚡ Benchmarks

SafeWebCore ships a [BenchmarkDotNet](https://benchmarkdotnet.org/) suite covering nonce generation, CSP header assembly, typed policy builders, preset instantiation, the middleware pipeline, and CSP report parsing.

```bash
cd benchmarks/SafeWebCore.Benchmarks
dotnet run -c Release
```

See **[docs/benchmarks.md](docs/benchmarks.md)** for scenario descriptions, running instructions, and result interpretation.

---

## 📖 Examples

Three complete, runnable ASP.NET Core applications demonstrating different integration patterns:

| Example | Framework | Key Features |
|---------|-----------|--------------|
| [**MinimalApi**](examples/MinimalApi/) | Minimal API | One-line A+ setup, inline nonce, CSP reporting, health probes |
| [**MvcApp**](examples/MvcApp/) | MVC + Razor Views | Typed policy builders, path policies, nonce TagHelpers, controller attributes |
| [**ApiService**](examples/ApiService/) | Web API Controllers | Custom CSP report sink, endpoint overrides, API preset |
| [**JwtBearerDemo**](examples/JwtBearerDemo/) | Minimal API + JWT | Fixed the dotnet/aspnetcore#67991 silent-401 bug: broken vs. fail-fast authority startup |
| [**RequestBlockingDemo**](examples/RequestBlockingDemo/) | Minimal API | Request blocking end to end: country/UA/path rules, a page for browsers and a status code for APIs, auto-ban, and a scanner verdict that becomes a real IP ban through the fraud bridge |


Each example is fully functional out of the box — just `dotnet run` from the example directory.

```bash
# Try each example
cd examples/MinimalApi && dotnet run
cd examples/MvcApp && dotnet run
cd examples/ApiService && dotnet run
```

See **[examples/README.md](examples/README.md)** for a detailed overview and feature matrix.

---

## 🔐 SafeWebCore.JwtBearer (companion module)

[![NuGet](https://img.shields.io/nuget/v/SafeWebCore.JwtBearer.svg?logo=nuget)](https://www.nuget.org/packages/SafeWebCore.JwtBearer)
[![NuGet Downloads](https://img.shields.io/nuget/dt/SafeWebCore.JwtBearer.svg?logo=nuget)](https://www.nuget.org/packages/SafeWebCore.JwtBearer)

Makes a **misconfigured or unreachable JWT authority fail loud before your users ever see a 401**,
and optionally hardens your token validation. It solves [dotnet/aspnetcore#67991](https://github.com/dotnet/aspnetcore/issues/67991)
(reported by **Stephan van Rooij**, milestone **".NET 12 Planning"**) today, on .NET 10:

- ⚡ **Fail fast or fail loud at startup** — a broken OpenID Connect authority (HTTP 4xx) stops the
  application with a clear error, or logs at `Error`, instead of silently returning `401` for
  everything with nothing in the logs.
- 🧪 **Static configuration checks** — HTTPS authority, audience/issuer consistency, `alg: none` rejected.
- 🛡️ **Token hardening** — require signed tokens, algorithm allow-list, `typ` header checks, audience/issuer
  enforcement, max clock skew / token lifetime, `jti`/`nbf`/`iat`.
- 🔁 **Runtime metadata logging** with optional **periodic re-validation** and **empty-JWKS detection**
  (`RequireSigningKeys`).

```bash
dotnet add package SafeWebCore.JwtBearer
```

```csharp
// One-liner: AddJwtBearer + hardening + startup authority validation (fail fast by default)
builder.Services.AddSafeWebCoreJwtBearer(
    o => o.Authority = "https://login.microsoftonline.com/organizations/v2.0",
    hardening => hardening.MaximumTokenLifetime = TimeSpan.FromHours(1));
```

Full API and options: **[`src/SafeWebCore.JwtBearer/README.md`](src/SafeWebCore.JwtBearer/README.md)** ·
Try it live: [`examples/JwtBearerDemo/`](examples/JwtBearerDemo/)

---

## 🚫 SafeWebCore.RequestBlocking (companion module)

[![NuGet](https://img.shields.io/nuget/v/SafeWebCore.RequestBlocking.svg?logo=nuget)](https://www.nuget.org/packages/SafeWebCore.RequestBlocking)
[![NuGet Downloads](https://img.shields.io/nuget/dt/SafeWebCore.RequestBlocking.svg?logo=nuget)](https://www.nuget.org/packages/SafeWebCore.RequestBlocking)

Blocks attacker traffic **before your endpoints run** — the fastest way to react when a country, a network or a
scanner starts hammering your site.

```bash
dotnet add package SafeWebCore.RequestBlocking
```

```csharp
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.UseCountryHeader("CF-IPCountry", "173.245.48.0/20"); // only believed from these ranges
    o.AllowOnlyNetherlands();                              // or o.BlockCountries("US")
    o.BlockIpRanges("203.0.113.0/24");
    o.BlockUserAgentTokens("sqlmap", "nikto");
    o.BlockPaths("/wp-admin*", "*.php");
    o.UseBlockedHtmlPage("Geen toegang", "Deze site is alleen bereikbaar vanuit Nederland.");
    o.AutoBan.Enabled = true;
});

app.UseSafeWebCoreRequestBlocking();   // first in the pipeline, after UseForwardedHeaders()
```

- 🌍 country allow/deny lists, IP + IPv4/IPv6 CIDR rules, user-agent tokens, wildcard paths
- 🧑‍💻 browsers get an optional self-contained page, API calls and scripts get only the status code
- 🔁 opt-in auto-ban for repeat offenders, replaceable `IIpBanStore` for multi-instance setups
- 🔒 header-based country/client-IP resolution only from `TrustedProxyIpRanges` (spoof-proof)
- 🔗 **cluster-wide bans** — `SafeWebCore.RequestBlocking.Redis` shares the ban list and the auto-ban counter over your sites and instances, so site B rejects what site A banned
- 📣 `IBlockedRequestSink` events for SIEM/mail/webhooks, metrics, fail-fast validation

```csharp
// One ban list for the whole cluster: site B rejects what site A banned.
builder.Services.AddSafeWebCoreRequestBlockingRedisStore("redis.internal:6379,abortConnect=false");
```

[![NuGet](https://img.shields.io/nuget/v/SafeWebCore.RequestBlocking.Redis.svg?logo=nuget)](https://www.nuget.org/packages/SafeWebCore.RequestBlocking.Redis)
[![NuGet Downloads](https://img.shields.io/nuget/dt/SafeWebCore.RequestBlocking.Redis.svg?logo=nuget)](https://www.nuget.org/packages/SafeWebCore.RequestBlocking.Redis)

```bash
dotnet add package SafeWebCore.RequestBlocking.Redis
```

Full API, options and defaults: **[`src/SafeWebCore.RequestBlocking/README.md`](src/SafeWebCore.RequestBlocking/README.md)** ·
Redis store: **[`src/SafeWebCore.RequestBlocking.Redis/README.md`](src/SafeWebCore.RequestBlocking.Redis/README.md)** ·
Incident playbook (edge first, then app): **[`docs/recipes/block-attackers.md`](docs/recipes/block-attackers.md)** ·
Runnable demo: **[`examples/RequestBlockingDemo/`](examples/RequestBlockingDemo/)**

### Fraud verdicts become bans

[`SafeWebCore.FraudDetection.RequestBlocking`](src/SafeWebCore.FraudDetection.RequestBlocking/README.md) is the bridge
between the two companion packages: when the detector recommends `BlockRequest` — or the risk level, suspicion score
or scanner signal crosses your threshold — the client address is banned in the same `IIpBanStore` the middleware
consults, so the next request costs one lookup. Authorized penetration tests are never banned.

```csharp
builder.Services.AddSafeWebCoreFraudDetection(o => o.EnablePenTestDetection = true);
builder.Services.AddFraudBanBridge(o =>
{
    o.BanDuration = TimeSpan.FromMinutes(30);
    o.MinimumRiskLevel = RiskLevel.High;
});
```

---

## 📚 Documentation

| Guide | Description |
|-------|-------------|
| [Getting Started](docs/getting-started.md) | Installation, minimal setup, and verifying your headers |
| [Examples](docs/examples.md) | Three complete sample projects (Minimal API, MVC, Web API) |
| [Security Headers](docs/security-headers.md) | Every security header explained with values and rationale |
| [CSP Configuration](docs/csp-configuration.md) | CSP builder, nonces, directives, and common scenarios |
| [Presets](docs/presets.md) | Strict A+ and app-profile presets, customization examples |
| [Advanced Configuration](docs/advanced-configuration.md) | Custom policies, CSP reporting, endpoint overrides, troubleshooting |
| [Benchmarks](docs/benchmarks.md) | Running benchmarks and interpreting results |
