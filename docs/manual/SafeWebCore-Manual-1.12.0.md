# SafeWebCore 1.12.0 — The Manual

Single-file export of the 24 chapters in [`docs/manual/src`](src). The PDF edition is [`docs/SafeWebCore-Manual-1.12.0.pdf`](../SafeWebCore-Manual-1.12.0.pdf).

---

# Preface

SafeWebCore is a **security-header middleware family** for ASP.NET Core. It writes the response headers that make a
browser refuse to do the unsafe thing — a strict `Content-Security-Policy` with a per-request nonce, HSTS, frame and
referrer rules, cross-origin isolation, Permissions-Policy — and it does it in one line, with an **A+** on
[securityheaders.com](https://securityheaders.com) as the target rather than an afterthought.

This manual describes version **1.10.0** of the library. It is written for the developer who has to ship a service, not
only for the developer who wants to read source code: every chapter explains the behaviour you can rely on, the behaviour
you should not rely on, and the code that exercises it.

## Who this manual is for

You will get the most out of it if you are comfortable with C#, `Program.cs`-style application setup and dependency
injection. No knowledge of the CSP specification is assumed. Where a term from the specification matters — nonce, strict
dynamic, report-only, reporting endpoint, network error logging — the chapter explains it in the terms a caller needs, and
stops there.

## How the manual is organised

The first four chapters are the shortest path to a working, A+-graded response:

- **Chapter 1** describes what the library does and the guarantees it makes.
- **Chapter 2** states, just as plainly, what it does not do.
- **Chapter 3** installs the package and produces the first graded response.
- **Chapter 4** explains the presets, which are the object most applications should start from.

Chapters 5 to 9 cover one part of the surface each: the options model, the Content Security Policy, nonces and the
Razor Tag Helpers, per-path policies, and per-endpoint overrides. Chapters 10 to 14 cover operations: report-only
rollout and violation reporting, the diagnostics endpoint, telemetry, custom policies with validation, and configuration
binding. Chapters 15 to 17 cover the companion packages — fraud detection, JWT bearer hardening, and the analyzers and
testing helpers. Chapter 18 is the architecture and the compatibility promise. Chapter 19 is a cookbook of complete
recipes, Chapter 20 turns the lens on this book, Chapter 21 is the option reference, Chapter 22 is request
blocking — the one chapter that answers an attack in progress — and Chapter 23 is the Redis store that shares the ban
list across a cluster.

You do not have to read the chapters in order. Each one starts from a complete example and refers to earlier chapters
only for background.

## Conventions

**One preset, then the exceptions.** Every chapter shows the shortest configuration that produces the behaviour it
describes, and only then the individual switches. A preset plus three overrides is easier to review than forty
assignments.

**Code is complete enough to compile.** Snippets omit `using` directives and the surrounding `Program.cs` boilerplate when
they are obvious, but every method call, property and argument name is the one in the documented API.

**Defaults are the contract.** Where a chapter says "by default", it quotes the initialiser in
`NetSecureHeadersOptions` or `CspOptions`. A release may never change one of those values silently — Chapter 18 explains
the promise and how it is enforced.

**Warnings are not errors.** A validation failure stops startup; a configuration that weakens a header is reported by the
diagnostics endpoint and by the analyzer package, not by an exception at runtime. Chapter 13 explains which is which.

**The manual is built from Markdown.** The chapters in `docs/manual/src` are the source of both the GitHub documentation
and the PDF. If you find a discrepancy between this text and the code, the code is the source of truth; please open an
issue so the text can be corrected. Chapter 20 describes how those files become the PDF you are reading.

> **Version note.** This manual is written against 1.10.0. The public API is covered by an approved snapshot in each
> package, so a change to a public member is a deliberate, reviewed event rather than an accident of a refactor. Code
> that compiled against 1.8.1 keeps compiling: every addition since then is additive, and the changelog records every
> addition and every change of behaviour.

## What you need

- The .NET SDK that can target **.NET 10** or **.NET 11**. The packages ship assemblies for both.
- A service you can restart. Security headers are response metadata; nothing about them needs a database, a queue or a
  deployment slot.
- For the optional diagnostics endpoint and the reports: an HTTP client, and nothing else.
- For building this manual: the .NET SDK and Chrome or Edge. Chapter 20 describes the build. That is a maintainer
  concern, not a requirement of the library.

---

# 1. What SafeWebCore Is

SafeWebCore is a middleware family that answers one question on every response: *which security headers should this
response carry, and with which values?* It answers it from configuration, once per request, and it writes the result
before the body is produced so that no later component has to remember to do it.

It answers six questions for a caller:

1. *What is the strictest thing this application can say?* — `AddNetSecureHeadersStrictAPlus()`, one line, the preset
   that grades A+ on securityheaders.com (Chapter 4).
2. *What does a browser-facing application need?* — the `Mvc`, `Blazor` and `SpaReverseProxy` presets, each a curated
   combination of headers and CSP directives rather than a pile of switches (Chapter 4).
3. *How do I write a policy that my own assets can live with?* — `CspOptions` and the fluent `CspBuilder`, a nonce that
   every `<script>` and `<style>` can quote, and `'strict-dynamic'` so that a nonced bootstrap script may load what it
   needs (Chapters 6 and 7).
4. *How do I apply a different policy to `/api` than to the site?* — path policies with longest-prefix matching
   (Chapter 8), and per-endpoint overrides for the exceptions that do not deserve a path policy (Chapter 9).
5. *How do I roll this out without breaking the site?* — report-only mode, a violation endpoint and a report sink
   (Chapter 10), plus a diagnostics endpoint that previews the effective policy without sending a request (Chapter 11).
6. *How do I know it is still doing what I configured?* — structured events and `System.Diagnostics.Metrics` counters,
   both opt-in (Chapter 12).

Everything else in the API exists to make those answers predictable: a validated options model, presets as data, one
composition root, and a public surface that is tracked symbol by symbol.

## One middleware, one decision

Every response passes the same pipeline: resolve the effective options, generate a nonce, write the headers, hand over to
the next middleware. There is no second code path for a preset, a path policy or a diagnostics preview — the preview
calls the same resolver, which is why it can be trusted to describe what will be sent.

```csharp
using SafeWebCore.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddNetSecureHeadersStrictAPlus();

var app = builder.Build();

app.UseNetSecureHeaders();

app.MapGet("/", () => "Hello, headers.");

app.Run();
```

The response to `/` now carries HSTS, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`,
`Permissions-Policy`, the cross-origin trio, and a `Content-Security-Policy` whose `script-src` is
`'nonce-<per request>' 'strict-dynamic' https:`.

## The nonce is the hinge

A nonce-based policy is the only strict policy that survives a modern front end. The middleware generates 256 bits of
randomness per request, base64-encodes it into 44 characters, exposes it as `HttpContext.GetCspNonce()` and substitutes
it into the `{nonce}` placeholder of the policy. A `<script>` without the matching `nonce` attribute does not run, and an
injected `<script>` cannot guess the value.

```csharp
app.Use(async (context, next) =>
{
    var nonce = context.GetCspNonce();   // null when CSP is disabled
    context.Response.Headers["X-Trace"] = nonce is null ? "no-csp" : "csp";
    await next();
});
```

## The family

SafeWebCore is not one package but a set of independent siblings. None of them references another, except the testing
helpers, which reference the core package on purpose.

| Package | Answers |
| --- | --- |
| `SafeWebCore` | The headers, the CSP, the presets, path policies, overrides, reporting, diagnostics and telemetry |
| `SafeWebCore.FraudDetection` | Who is on the other end, and does their story hold together (Chapter 15) |
| `SafeWebCore.JwtBearer` | Is the token authority reachable and configured, and is the token itself hardened (Chapter 16) |
| `SafeWebCore.Analyzers` | Does this code configure the middleware in a way that cannot work (Chapter 17) |
| `SafeWebCore.Testing` | Assertions and a test host for a suite that has to prove the headers (Chapter 17) |

## What a graded response looks like

The point of the library is not that headers exist; it is that they are the *right* headers with values that a security
scanner accepts. `StrictAPlus` is defined as data in `SecurePresets`, and the first chapter of any review should be to
read that method: it is the specification of "A+", in code.

---

# 2. What SafeWebCore Is Not

A library is defined as much by what it refuses to do. Each line below is a deliberate boundary, not a gap on a
roadmap; if your requirement falls on the wrong side of one, Chapter 4 or Chapter 13 will usually point at the supported
way to get what you need.

**It is not a web application firewall.** The headers it writes constrain what a *browser* will execute or load. They do
not inspect a request, score it, or block it. Traffic that never reaches a browser — an API client, a scraper, a
`curl` — is unaffected by any header here.

**It does not sanitize your HTML, and it does not rewrite it.** `'strict-dynamic'` and a nonce stop injected scripts from
running; they do not make an injected string safe. Markup that must run with the nonce gets the attribute from the Razor
Tag Helpers (Chapter 7), from `GetCspNonce()`, or it does not run. There is no output rewriting in the middleware.

**It is not an authentication or authorization mechanism.** `SafeWebCore.JwtBearer` hardens and validates the
configuration of the JWT handler you already have (Chapter 16). It does not issue, refresh or revoke tokens, and it does
not decide who may call what.

**It does not store, aggregate or forward CSP violation reports.** `UseCspReport()` parses the report, hands it to every
registered `ICspReportSink` and answers `204`. Where a report goes — a log, a table, an alert — is your decision, made by
writing a sink (Chapter 10).

**It does not remove a header that a different layer adds later.** `RemoveServerHeader` and `RemoveXPoweredBy` delete the
header in `OnStarting`, which catches Kestrel and most modules, but a reverse proxy, a CDN or an IIS module that appends
after that point is out of reach. Chapter 11's diagnostics endpoint says so in its warnings, and no configuration here
changes it.

**It does not submit your domain to the HSTS preload list.** `HstsValue` can carry `preload`, which tells a browser the
site is a candidate; the submission is a form on `hstspreload.org` and a decision about every subdomain you own.

**It does not test your site against a browser.** The tests in this repository assert the headers on a response. Whether
a page actually works under the policy is a browser question, and the honest way to answer it is report-only mode
(Chapter 10) on real traffic.

**It does not make a weak policy strong.** If an application needs `'unsafe-inline'`, or `'unsafe-eval'`, or a wildcard
source, the middleware will write it — `CspOptions` accepts any string — and the analyzer package will tell you that the
result is weak (`SWC003`, `SWC004`, Chapter 17). It cannot invent a policy that your front end does not support.

**It does not replace a dependency or platform update.** HSTS, COOP/COEP and Trusted Types are only as good as the
runtime underneath them; the framework version you run is still your decision.

> **The boundary in one sentence:** SafeWebCore owns the response headers and the policy they describe. Everything the
> headers protect against happens in the browser; everything that produces the HTML, the token or the request is
> somebody else's component.

---

# 3. Installation and the First A+ Response

## Install

The core package is `SafeWebCore`. The companion packages are separate and optional.

```bash
dotnet add package SafeWebCore
```

```xml
<PackageReference Include="SafeWebCore" Version="1.10.0" />
```

The package ships two assemblies: `lib/net10.0` and `lib/net11.0`. A .NET 11 application resolves the build compiled
against .NET 11 (C# 15, the .NET 11 JIT); a .NET 10 application keeps the `net10.0` build. The public API is identical,
and the dependency floors of the `net10.0` asset are the ones that shipped in 1.8.1.

## The first response

Two calls: one registers the services and the options, one adds the middleware. Order matters only in that the
registration must happen before `builder.Build()`.

```csharp
using SafeWebCore.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddNetSecureHeadersStrictAPlus();

var app = builder.Build();

app.UseNetSecureHeaders();

app.MapGet("/", () => "Hello, headers.");

app.Run();
```

Ask for the headers and read them back:

```bash
curl -sS -D - http://localhost:5000/ -o /dev/null
```

```text
HTTP/1.1 200 OK
Strict-Transport-Security: max-age=31536000; includeSubDomains; preload
X-Frame-Options: DENY
X-Content-Type-Options: nosniff
Referrer-Policy: strict-origin-when-cross-origin
Permissions-Policy: camera=(), microphone=(), geolocation=()
Cross-Origin-Embedder-Policy: require-corp
Cross-Origin-Opener-Policy: same-origin
Cross-Origin-Resource-Policy: same-origin
X-DNS-Prefetch-Control: off
X-Permitted-Cross-Domain-Policies: none
Content-Security-Policy: default-src 'none'; script-src 'nonce-Kf3…' 'strict-dynamic' https:; style-src 'nonce-Kf3…'; …
```

That response is what a scanner grades A+. Three details are worth noticing, because they come back in later chapters:

- The nonce is different on every request; the policy is assembled from a template computed once, with the nonce
  substituted per request.
- `Server` is gone: `RemoveServerHeader` defaults to `true` and deletes it in `OnStarting`, so a component that adds it
  later still loses it.
- No CSP violation is possible yet in the sense that matters: an inline `<script>` without the nonce will be blocked,
  which is the point, and Chapter 7 shows how to give your own scripts the attribute.

## Development, staging, production

HSTS on `localhost` is harmless (browsers ignore it for non-HTTPS origins) but useless, and a strict CSP on a
development machine that serves from a live-reload server is a nuisance. The `ForEnvironment` overloads exist for that:
they take the environment name and fall back to report-only when it is not production.

```csharp
builder.Services.AddNetSecureHeadersStrictAPlusForEnvironment(builder.Environment);
```

Chapter 10 describes exactly what those overloads change and how to prove it in one request.

## A first test, before the first bug report

The testing helpers turn "the headers are there" into one assertion, so the first test costs a minute.

```csharp
using SafeWebCore.Testing;

[Fact]
public async Task HomePage_CarriesSecurityHeaders()
{
    using var host = TestHostBootstrapExtensions.CreateSafeWebCoreTestHost();
    using var client = host.GetTestClient();

    var response = await client.GetAsync("/");

    response.AssertHasSecurityHeaders();
    response.AssertHasCspEnforceMode();
    response.AssertHasNonceInCsp();
}
```

**The package** is installed; **the response** is graded; **the suite** can prove it. Chapter 4 replaces the one-line
strict preset with a preset chosen for the application's shape, and Chapter 10 replaces enforcement with a report-only
rollout when the application is not ready for it yet.

---

# 4. Presets

A preset is a complete `NetSecureHeadersOptions` tuned for a shape of application. It is not a mode: it is data, produced
by a public static method in `SecurePresets`, which you can read, copy, adjust or ignore. That design is why a preset can
be reviewed in a pull request like any other object.

## The registration methods

Each preset has an extension method that registers the services with that preset applied:

| Method | For |
| --- | --- |
| `AddNetSecureHeadersStrictAPlus()` | Anything that can live with the strictest policy — a site with no inline script except what carries the nonce |
| `AddNetSecureHeadersApiPreset()` | JSON services: the browser-oriented headers are the point, the CSP is minimal |
| `AddNetSecureHeadersOwaspApiPreset()` | API services that want the OWASP-recommended set |
| `AddNetSecureHeadersMvcPreset()` | Server-rendered MVC and Razor Pages |
| `AddNetSecureHeadersBlazorPreset()` | Blazor Server or WebAssembly with the framework's needs |
| `AddNetSecureHeadersBlazorWebSocketPreset()` | Blazor Server that also opens the SignalR socket |
| `AddNetSecureHeadersSpaReverseProxyPreset()` | A SPA served behind the same origin as its API |
| `AddNetSecureHeadersReverseProxyPreset()` | An application that sits behind a proxy and must not claim otherwise |
| `AddNetSecureHeadersSwagger()` / `AddNetSecureHeadersNSwagPreset()` | Development-time API documentation |
| `AddNetSecureHeadersFromConfiguration(...)` | A preset-free path: bind the whole model from `IConfiguration` (Chapter 14) |

## What each one emphasises

| Preset | Emphasises | Notable choices |
| --- | --- | --- |
| `StrictAPlus` | The scanner's A+ with nothing relaxed | Everything enabled, `default-src 'none'`, nonce + `'strict-dynamic'`, cross-origin isolation on |
| `Api` | Correct for JSON, quiet for clients | HSTS, `nosniff`, frame and referrer rules; CSP limited to what an API needs |
| `ApiMinimal` | The smallest set that is still safe | The headers that cost nothing and break nothing |
| `OwaspApi` | The OWASP API Security set | The `Api` headers plus the OWASP additions |
| `Mvc` | Server-rendered HTML | A policy that a Razor view can satisfy with Tag Helpers |
| `Blazor` | The framework's script and style needs | Relaxations limited to what Blazor itself requires |
| `BlazorWebSocket` | Blazor Server over SignalR | The same, with `connect-src` for the socket |
| `SpaReverseProxy` | One origin for site and API | A policy that allows the SPA bundle without `'unsafe-inline'` |
| `ReverseProxy` | Honesty about the deployment | Choices that do not double-apply proxy-level headers |
| `Swagger` / `NSwag` | Documentation pages | What the tooling's inline script needs, for development |

## Applying a preset by hand

`ApplyPreset` copies every value from the preset onto the instance, and `Clone` returns an independent copy. That makes the
"preset, then the exceptions" pattern explicit:

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());

    // the exceptions, next to the preset they modify
    options.Csp = new CspBuilder()
        .ConnectSrc("'self' https://api.example.com")
        .ImgSrc("'self' https://cdn.example.com data:")
        .Build();

    options.EnableNel = true;
    options.NelValue = """{"report_to":"default","max_age":2592000}""";
    options.ReportingEndpoints =
    [
        new ReportingEndpointOptions { Group = "default", Url = "https://reports.example.com/csp" }
    ];
});
```

Two rules keep this readable. First, apply the preset **first** and adjust after it, so the exceptions are visibly
exceptions. Second, prefer replacing the whole `Csp` value with a builder chain over assigning twenty directives — the
builder is a record `with` expression per call, so the result is immutable and comparable in a test.

## Preset as a path policy

A path policy needs the same data as the application default, plus a prefix. `ApiPath` and `OwaspApiPath` return a
`PathPolicyOptions` for exactly that, and take an optional customization callback:

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());

    options.PathPolicies =
    [
        SecurePresets.ApiPath("/api"),
        SecurePresets.OwaspApiPath("/api/admin", api => api.EnableNel = true)
    ];
});
```

Chapter 8 explains the matching rules; Chapter 9 explains when an endpoint override is the better tool than a path
policy.

## Choosing

Start from the shape, not from the headers:

- **A browser loads your HTML and your scripts are yours** → `Mvc`, `Blazor` or `SpaReverseProxy`.
- **The only browser that talks to you is the one rendering documentation** → `Api` or `OwaspApi`.
- **You are not sure and can afford the strict version** → `StrictAPlus`, then relax one directive at a time, driven by
  the report-only evidence of Chapter 10.

> **Presets do not change between releases.** A preset is documented output: if 1.9.0 relaxed a directive that 1.8.1
> emitted, every application that relied on the old value would silently lose protection. Additive options are how a
> preset grows (Chapter 18).

---

# 5. The Options Model

Everything the middleware writes comes from one object: `NetSecureHeadersOptions`. It is a mutable class with defaults,
so it binds from configuration, reads like a settings file and can be validated. Its `Csp` property is a **record**, so a
policy is replaced rather than mutated.

## The shape

| Group | Members | What they control |
| --- | --- | --- |
| Transport | `EnableHsts`, `HstsValue` | `Strict-Transport-Security` |
| Framing | `EnableXFrameOptions`, `XFrameOptionsValue` | `X-Frame-Options` |
| Sniffing | `EnableXContentTypeOptions`, `XContentTypeOptionsValue` | `X-Content-Type-Options` |
| Referrer | `EnableReferrerPolicy`, `ReferrerPolicyValue` | `Referrer-Policy` |
| Permissions | `EnablePermissionsPolicy`, `PermissionsPolicyValue` | `Permissions-Policy` |
| Cross-origin | `EnableCoep` / `CoepValue`, `EnableCoop` / `CoopValue`, `EnableCorp` / `CorpValue` | COEP, COOP, CORP |
| Legacy and hints | `EnableXDnsPrefetchControl`, `EnableXPermittedCrossDomainPolicies`, `EnableOriginAgentCluster`, `EnableXRobotsTag`, `EnableClearSiteData` (each with a `…Value`) | The remaining headers |
| Server identity | `RemoveServerHeader`, `RemoveXPoweredBy` | Removal in `OnStarting` |
| CSP | `EnableCsp`, `UseCspReportOnly`, `Csp` | The policy and its mode |
| Reporting | `EnableNel`, `NelValue`, `ReportingEndpoints` | `Network-Error-Logging` and `Reporting-Endpoints` |
| Extension points | `PathPolicies`, `AdditionalHeaders`, `CustomPolicies` | Chapters 8, 13 and 9 |

## Defaults

The defaults are the contract, and they are deliberately the strict ones for the headers that cost nothing:

| Option | Default |
| --- | --- |
| `EnableHsts`, `HstsValue` | `true`, `max-age=31536000; includeSubDomains; preload` |
| `EnableXFrameOptions`, `XFrameOptionsValue` | `true`, `DENY` |
| `EnableXContentTypeOptions`, `XContentTypeOptionsValue` | `true`, `nosniff` |
| `EnableReferrerPolicy`, `ReferrerPolicyValue` | `true`, `strict-origin-when-cross-origin` |
| `EnablePermissionsPolicy`, `PermissionsPolicyValue` | `true`, `camera=(), microphone=(), geolocation=()` |
| `EnableCoep` / `EnableCoop` / `EnableCorp` | `true` / `true` / `true` (`require-corp`, `same-origin`, `same-origin`) |
| `EnableXDnsPrefetchControl`, `EnableXPermittedCrossDomainPolicies` | `true` (`off`, `none`) |
| `EnableOriginAgentCluster`, `EnableXRobotsTag`, `EnableClearSiteData` | `false` — they change behaviour and must be opted into |
| `RemoveServerHeader`, `RemoveXPoweredBy` | `true`, `false` |
| `EnableNel` | `false` |
| `EnableCsp`, `UseCspReportOnly` | `true`, `false` |

> **Why some default to `false`.** `Origin-Agent-Cluster` changes how the origin behaves, `X-Robots-Tag: noindex` removes
> a site from search results, and `Clear-Site-Data` deletes a visitor's storage. Defaulting those on would be a
> behaviour change disguised as a security default, so each one is opt-in.

## Configuring

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.EnableOriginAgentCluster = true;
    options.EnableClearSiteData = false;      // keep the default explicitly, if it matters
    options.RemoveXPoweredBy = true;

    options.ReferrerPolicyValue = new ReferrerPolicyBuilder()
        .StrictOriginWhenCrossOrigin()
        .Build();
});
```

The typed builders (`ReferrerPolicyBuilder`, `PermissionsPolicyBuilder`, `CrossOriginPolicyBuilder`) exist for the three
values that are easy to get subtly wrong; see Chapter 13. Everything else is a string, and the validator (Chapter 13)
checks the combinations.

## Validation fails at startup

`AddNetSecureHeaders` registers `NetSecureHeadersOptionsValidator` and calls `ValidateOnStart()`. A configuration that
cannot work — `UseCspReportOnly` without `EnableCsp`, a path policy with an empty prefix, two policies with the same
normalised prefix, an `AdditionalHeaders` entry that names a header the library owns — stops the application at startup
with the message that says how to fix it. That is intentional: a header misconfiguration that survives until the first
request is a misconfiguration nobody sees.

```text
OptionsValidationException: Path policy '/api': UseCspReportOnly requires EnableCsp to be true.
Fix: set EnableCsp = true, or set UseCspReportOnly = false.
```

## Presets are options too

`SecurePresets.Mvc()` returns a `NetSecureHeadersOptions`; `ApplyPreset` copies its values onto yours. There is no
separate "preset mode" and no hidden state: after the copy, the object is the whole configuration, and a test can assert
it directly (Chapter 4).

---

# 6. Content Security Policy

The policy is the part of the library that has to be designed rather than switched on. `CspOptions` is a record with one
init-only string per directive, a `{nonce}` placeholder, and a `Build()` that turns the non-empty values into the header
value.

## The policy object

```csharp
public sealed record CspOptions
{
    public string DefaultSrc { get; init; } = "none";
    public string ScriptSrc { get; init; } = "'nonce-{nonce}' 'strict-dynamic' https:";
    public string StyleSrc { get; init; } = "'nonce-{nonce}'";
    public string ImgSrc { get; init; } = "'self' https: data:";
    public string ObjectSrc { get; init; } = "none";
    public string BaseUri { get; init; } = "none";
    public string FormAction { get; init; } = "'self'";
    public string FrameAncestors { get; init; } = "none";
    public bool EnableUpgradeInsecureRequests { get; init; } = true;
    // …one property per directive, empty string means "not emitted"
}
```

`Build()` is where the value is assembled: a directive with an empty value is skipped entirely, `'none'` stays `'none'`,
and `upgrade-insecure-requests` is appended as a valueless directive when enabled. The result is cached per policy
instance by the middleware — the header is not re-concatenated on every request, only the nonce is substituted.

| Default | Value | Why |
| --- | --- | --- |
| `DefaultSrc` | `'none'` | Deny by default; every allowed source is named explicitly |
| `ScriptSrc` | `'nonce-{nonce}' 'strict-dynamic' https:` | A nonced script may load further scripts; no inline string injection |

For WebAssembly, add the CSP Level 3 keyword `'wasm-unsafe-eval'` to `ScriptSrc` (or `ScriptSrcElem`) instead of
`'unsafe-eval'`: it permits `WebAssembly.compile`/`instantiate` without re-opening `eval()` for JavaScript.
| `StyleSrc` | `'nonce-{nonce}'` | Styles need the nonce too, which is why the Tag Helper exists |
| `ImgSrc` | `'self' https: data:` | The combination that almost every site needs |
| `ObjectSrc`, `BaseUri`, `FrameAncestors` | `'none'` | The three most common injection amplifiers |
| `FormAction` | `'self'` | Forms may only post back to you |

## Building a policy

`CspBuilder` is a fluent wrapper over record `with` expressions. Each call returns a new builder holding the updated
record, and `Build()` returns the record.

```csharp
var csp = new CspBuilder()
    .DefaultSrc("'none'")
    .ScriptSrc("'nonce-{nonce}' 'strict-dynamic' https:")
    .StyleSrc("'nonce-{nonce}'")
    .ImgSrc("'self' https: data: https://cdn.example.com")
    .FontSrc("'self' https://fonts.example.com")
    .ConnectSrc("'self' https://api.example.com")
    .FrameAncestors("'none'")
    .UpgradeInsecureRequests()
    .Build();
```

Assign it where the policy belongs:

```csharp
builder.Services.AddNetSecureHeaders(options => options.Csp = csp);
```

Or as part of a preset-and-adjust block (Chapter 4). Because `CspOptions` is a record, this is also a value you can
compare in a test:

```csharp
Assert.Equal("'none'", csp.DefaultSrc);
Assert.Contains("'strict-dynamic'", csp.ScriptSrc, StringComparison.Ordinal);
```

## `{nonce}` is a placeholder, not a template language

The only substitution the library performs is `{nonce}` → the request's nonce. Everything else is literal. That keeps
the value predictable and makes the policy safe to log at startup (the placeholder is not secret). It also means:

- A policy without `{nonce}` is legal — it simply has no nonce, and the Tag Helpers have nothing to inject.
- A policy that relies on `{nonce}` **must** be enforced or reported as a browser would see it; if you strip the
  directive, scripts stop loading. The diagnostics endpoint (Chapter 11) shows the policy with the placeholder intact.
- Two occurrences of `{nonce}` (for example `script-src` and `style-src`) are both substituted. That is how the default
  policy authorises its own styles.

## Report-only and reporting

`UseCspReportOnly = true` sends the same policy in `Content-Security-Policy-Report-Only` instead, which browsers evaluate
but do not enforce. Chapter 10 covers the rollout, `MapSafeWebCoreDiagnostics` shows both modes, and
`WithCspMode(CspEndpointMode.ReportOnly)` (Chapter 9) overrides the mode per endpoint.

Directive-level reporting is available through `ReportUri` (legacy, per-directive URLs) and `ReportTo` (the Reporting API
group name that matches a `ReportingEndpoints` entry):

```csharp
options.ReportingEndpoints =
[
    new ReportingEndpointOptions { Group = "default", Url = "https://reports.example.com/csp" }
];
options.Csp = new CspBuilder().ReportTo("default").Build();
```

## Trusted Types and fenced frames

Two CSP Level 4 features are exposed as plain directives, because they are still rolling out:

```csharp
options.Csp = new CspBuilder()
    .RequireTrustedTypesFor("'script'")
    .TrustedTypes("default policy")
    .FencedFrameSrc("'none'")
    .Build();
```

They are off by default. Turning `require-trusted-types-for 'script'` on is a code change in the application — every
`innerHTML` assignment must go through a Trusted Types policy — and the analyzer rule `SWC004` (Chapter 17) reports a
policy that names a broad source next to them.

---

# 7. Nonces and Tag Helpers

A nonce is the difference between a policy that is strict and a policy that is usable. SafeWebCore generates one per
request, exposes it to your code, and — in Razor — injects it into the tags that need it.

## What the middleware does per request

1. Generates **32 bytes** of cryptographically secure randomness (256 bits; the CSP Level 3 minimum is 128).
2. Base64-encodes them into **44 characters** (`NonceService.NonceLength`).
3. Stores the string in `HttpContext.Items` under `NetSecureHeaders.CspNonceKey` (`"CspNonce"`).
4. Substitutes it for every `{nonce}` in the policy it writes.

The generation path is allocation-light on purpose: `GenerateNonce()` uses `stackalloc` for both buffers and allocates
only the resulting string, and `TryWriteNonce(Span<char>, out int)` writes into a caller-supplied span and allocates
nothing at all. The latter exists for a response that is composed into a pooled buffer.

```csharp
public string GenerateNonce();                                   // one allocation: the string
public bool TryWriteNonce(Span<char> destination, out int written); // zero allocations
```

## Reading the nonce

`GetCspNonce()` is the supported way; it returns `null` when CSP is disabled or the middleware did not run for this
request.

```csharp
app.Use(async (context, next) =>
{
    if (context.GetCspNonce() is { } nonce)
    {
        context.Response.Headers["X-Csp-Nonce-Length"] = nonce.Length.ToString(CultureInfo.InvariantCulture);
    }

    await next();
});
```

In Razor, `Context` is the `HttpContext`, so the same extension works inline:

```cshtml
<script nonce="@Context.GetCspNonce()">
    window.bootstrap = { analytics: false };
</script>
```

## The Tag Helpers

Two tag helpers add the attribute automatically, so a view never has to remember:

| Tag Helper | Applies to |
| --- | --- |
| `CspScriptNonceTagHelper` | `<script>` elements that do not already carry a `nonce` |
| `CspStyleNonceTagHelper` | `<style>` elements that do not already carry a `nonce` |

Register them once, in `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, SafeWebCore
```

After that, a view writes ordinary markup and the attribute appears:

```cshtml
<script>
    // runs, because the middleware's nonce is on the tag
    document.getElementById("clock").textContent = new Date().toLocaleTimeString();
</script>
```

An explicit `nonce` value on the element is left alone: the helpers add, never overwrite. That makes them safe next to a
component that manages its own nonce.

## What `'strict-dynamic'` changes

With `'strict-dynamic'` in `script-src`, a script that carries the nonce may load further scripts without listing their
URLs, and host allow-lists in `script-src` are ignored by browsers that implement it. Two consequences follow, and both
are worth designing for:

- A `<script src="https://cdn.example.com/app.js" nonce="…">` is allowed; the same tag without the nonce is not, even
  though the host is reachable.
- Code that injects a `<script>` element from a nonced script works; the same injection from a non-script context
  (a form handler in HTML) does not.

Removing `'strict-dynamic'` returns the policy to host allow-listing, which is weaker but easier to retrofit. Both are
one string; Chapter 10 is how you find out which one your site actually needs.

## Rules that keep the nonce a nonce

- **Never cache it.** A nonce that outlives its request is a nonce an attacker can read from a cached page.
- **Never log it.** It is not a secret in the cryptographic sense, but a logged nonce is a published one.
- **Never reuse it across responses**, including error pages or a cached HTML fragment. The middleware generates a new
  one per request, which is exactly the property that makes the scheme work.
- **Do not put it in a URL.** It belongs in the header and in the attribute, nowhere else.

---

# 8. Path Policies

One application rarely has one header policy. The marketing site, the JSON API and the file download endpoint want
different CSP values, and a single global configuration forces the loosest of them on everyone. Path policies fix that
with a list of prefix-and-options pairs.

## The model

```csharp
public sealed class PathPolicyOptions
{
    public string PathPrefix { get; set; } = string.Empty;
    public NetSecureHeadersOptions Options { get; set; } = new();
}
```

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());

    options.PathPolicies =
    [
        SecurePresets.ApiPath("/api"),
        SecurePresets.OwaspApiPath("/api/admin"),
        new PathPolicyOptions
        {
            PathPrefix = "/downloads",
            Options = SecurePresets.ApiMinimal()
        }
    ];
});
```

## The matching rules

Four rules, all of them observable:

1. **The prefix is normalised at startup.** A missing leading slash is added, so `api` and `/api` are the same prefix.
2. **Matching is segment-aware and case-insensitive.** `/api` matches `/api`, `/api/` and `/api/orders/42`, and does
   **not** match `/apix` or `/apiary`.
3. **The longest matching prefix wins.** With `/api` and `/api/admin` configured, a request to `/api/admin/users` gets
   the second one, whatever order they were declared in. The resolver sorts once, at startup, by prefix length.
4. **No match means the global options.** A request that matches nothing keeps the configuration you passed to
   `AddNetSecureHeaders`, which is also what the diagnostics endpoint reports as "uses global policy".

Resolution happens per request but allocates nothing: the policies are pre-built — prefix, effective options, CSP
template and Reporting-Endpoints value — into an internal list that the middleware walks by index and exits on the first
match.

## What a policy changes

A path policy carries a complete `NetSecureHeadersOptions`, not a delta. That is deliberate: it means a policy can be
built by a preset (`ApiPath`) or by hand, and there is no merge order to reason about. The cost is that a policy which
only wants to change one header still has to start from a complete object — `SecurePresets.ApiPath(...)` is the
convenience for the common case:

```csharp
options.PathPolicies =
[
    SecurePresets.ApiPath("/api", api =>
    {
        api.EnableNel = true;
        api.NelValue = """{"report_to":"default","max_age":2592000}""";
    })
];
```

## Duplicates and empty prefixes fail at startup

The validator (Chapter 5) rejects two policies whose prefixes normalise to the same string, and any policy whose prefix
is null, empty or whitespace:

```text
Duplicate path policy prefix '/api' is not allowed. Path prefixes are normalized, so values like '/api' and 'api' collide.
Path policy prefix must not be null, empty, or whitespace. Fix: use a concrete path such as '/api' or '/admin'.
```

A duplicate would make the winner depend on declaration order, which is exactly the kind of invisible rule this library
refuses to have.

## When not to use a path policy

A path policy is the right tool when the split is **structural** — an API area, a downloads area, an admin area. It is
the wrong tool for a single endpoint that needs an exception; use the endpoint metadata of Chapter 9 instead, because a
policy per endpoint turns the configuration into a routing table nobody reviews.

---

# 9. Endpoint Overrides

Path policies split an application by area. Endpoint overrides handle the individual exceptions: the health check that
must not be graded, the webhook that must not receive a policy, the one report that has to be enforced while the rest is
still report-only.

## Two things can be overridden

| Override | Extension | Effect |
| --- | --- | --- |
| Skip the middleware | `SkipNetSecureHeaders()` | No security headers at all for this endpoint |
| Force the CSP mode | `WithCspMode(CspEndpointMode.Enforce \| CspEndpointMode.ReportOnly)` | This endpoint sends the CSP in the named mode, whatever the options say |

```csharp
app.MapGet("/health", () => Results.Ok("up")).SkipNetSecureHeaders();

app.MapGet("/api/report", () => Results.Ok()).WithCspMode(CspEndpointMode.Enforce);
```

In MVC the same behaviour is an attribute on the action or the controller — the extension methods add the same metadata
that the attributes carry:

```csharp
[SkipNetSecureHeaders]
public IActionResult Index() => View();

[CspMode(CspEndpointMode.ReportOnly)]
public IActionResult Preview() => View();
```

## Precedence

The order is fixed and documented, because an "it depends" here is a bug waiting to happen:

1. **`SkipNetSecureHeaders` wins over everything.** The middleware hands the request to the next component before it
   resolves a policy, so a skipped endpoint has no headers, no nonce and no event.
2. **`CspMode` wins over the path policy and the global options** for the *mode only*. The rest of the header set still
   comes from the path policy that matched.
3. **Path policy wins over global options** (Chapter 8).
4. **Global options are last.**

```text
Request  /api/admin/users      path policy /api/admin      → its header set
         + [CspMode(ReportOnly)]                          → its CSP sent report-only
Request  /health + [Skip…]                                 → no headers at all
```

## What a skipped endpoint gives up

Everything the middleware does, not only the headers: no `OnStarting` removal of `Server`, no nonce in
`HttpContext.Items`, no `HeadersApplied` metric and no security event. That is usually what you want for a probe from a
load balancer — and it is the reason to use it narrowly. A skipped endpoint inside an otherwise covered application is a
hole in the report; the diagnostics endpoint (Chapter 11) does not know about it, and the analyzer package does not
either.

## Choosing between the two tools

| Situation | Tool |
| --- | --- |
| A whole area with its own policy | Path policy (Chapter 8) |
| One endpoint that must not be touched (health, webhook, static file) | `SkipNetSecureHeaders()` |
| One endpoint that must be enforced earlier than the rest | `WithCspMode(CspEndpointMode.Enforce)` |
| One endpoint that must stay report-only while the rest enforces | `WithCspMode(CspEndpointMode.ReportOnly)` |
| A header value for one endpoint | A custom policy with a path check (Chapter 13), not an override |

> **The override is metadata, not magic.** `SkipNetSecureHeaders()` and `WithCspMode()` attach metadata the middleware
> reads from `HttpContext.GetEndpoint()`. An endpoint that is not routed — a middleware-terminated request, a static
> file served before routing — has no metadata, so nothing is overridden. Put `UseRouting()` before
> `UseNetSecureHeaders()` when you rely on either.

---

# 10. Report-Only Rollout and Reporting

A strict policy on an existing site is a change that breaks things, and the breakage is invisible until a user hits it. The
way to make that change safely is a report-only rollout: send the policy in the header a browser evaluates but does not
enforce, collect what it would have blocked, fix the site, then enforce.

## The report-only switch

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());
    options.UseCspReportOnly = true;         // CSP travels in Content-Security-Policy-Report-Only
});
```

The header name changes; the policy value does not. Everything else — the nonce, the other headers — is unaffected. Two
rules apply:

- `UseCspReportOnly` requires `EnableCsp`; the combination is rejected at startup (Chapter 5).
- Report-only is per configuration. A path policy or an endpoint override may be report-only while the rest enforces
  (Chapters 8 and 9).

The `ForEnvironment` overloads are the shortest way to make the difference deliberate:

```csharp
builder.Services.AddNetSecureHeadersStrictAPlusForEnvironment(builder.Environment);
// production: enforced. every other environment: report-only.
```

## Receiving the reports

Browsers send a report as a `POST` to the URL named by `report-uri`, or to the endpoint named by a Reporting API group.
`UseCspReport()` is the handler for both shapes:

```csharp
app.UseCspReport();   // POST /csp-report
```

| Aspect | Behaviour |
| --- | --- |
| Path | `/csp-report`, POST only. Any other request passes through untouched |
| Content types | the legacy `application/csp-report` object and the Reporting API array (`application/reports+json`) |
| Parsing | `CspViolationReport`, with `document-uri`, `violated-directive`, `effective-directive`, `blocked-uri`, `disposition`, `status-code`, `source-file`, line and column, and `sample` |
| Result | `204 No Content` when every sink accepted it, `400 Bad Request` on an unparsable payload |
| Sinks | every `ICspReportSink` in the container, in registration order |

Point the policy at it:

```csharp
options.ReportingEndpoints =
[
    new ReportingEndpointOptions { Group = "default", Url = "https://app.example.com/csp-report" }
];
options.Csp = new CspBuilder().ReportTo("default").Build();
```

## Writing a sink

A sink is an `ICspReportSink` in the container. The default one logs a warning per violation; registering your own adds
to it rather than replacing it, because the default is added with `TryAddEnumerable`.

```csharp
using SafeWebCore.Abstractions;
using SafeWebCore.Models;

public sealed class ViolationTableSink(ILogger<ViolationTableSink> logger) : ICspReportSink
{
    public Task WriteAsync(CspViolationReport report, CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "CSP blocked {Blocked} on {Document} ({Directive})",
            report.BlockedUri,
            report.DocumentUri,
            report.EffectiveDirective);

        return Task.CompletedTask;
    }
}
```

```csharp
builder.Services.AddSingleton<ICspReportSink, ViolationTableSink>();
```

Two design notes from the production use this was built for: the sink receives the parsed report, not a `JsonElement`, so
it does not have to re-implement the two payload shapes; and a throwing sink does not stop the others — each is invoked
inside its own `try`, exactly like the event dispatcher of Chapter 12.

## Network Error Logging

`Network-Error-Logging` is the Reporting API's sibling for transport failures. It is opt-in because it requires the
Reporting API group to exist:

```csharp
options.EnableNel = true;
options.NelValue = """{"report_to":"default","max_age":2592000}""";
```

The validator checks that `NelValue` looks like a JSON object with the recommended `report_to` and `max_age` fields, and
warns when the reporting group it names is not configured. Chapter 11 shows the same finding in the diagnostics output.

## A rollout that survives review

1. Turn on `UseCspReportOnly` for the whole application. Enforce nothing yet.
2. Register a sink that records `effective-directive` and `blocked-uri` with a count, not one log line per hit.
3. Wait a week. Add the sources the report proves you need — a CDN, an analytics host, an inline script that needs a
   nonce (Chapter 7) — and re-deploy in report-only.
4. When the report goes quiet for the paths that matter, enforce one path policy at a time (Chapter 8).
5. Keep the reporting endpoint. It costs nothing and it is how the next regression announces itself.

---

# 11. The Diagnostics Endpoint

Configuration is invisible. The diagnostics endpoint makes it visible: it answers *what would this request receive, and
why* without sending that request to a real endpoint.

## Mapping it

```csharp
app.MapSafeWebCoreDiagnostics();                    // GET /safewebcore/diagnostics
app.MapSafeWebCoreDiagnostics("/_diag/headers");    // or wherever your policy allows
```

It answers `GET` with two optional query parameters:

| Parameter | Meaning |
| --- | --- |
| `path` | The request path to resolve. Defaults to `/` |
| `cspMode` | `Enforce` or `ReportOnly`, to preview an endpoint override (Chapter 9) |

```bash
curl -sS "http://localhost:5000/safewebcore/diagnostics?path=/api/orders/42" | jq
```

## What it returns

A JSON snapshot built by the same resolver the middleware uses, so it cannot disagree with what a request would get:

| Field | Meaning |
| --- | --- |
| `path` | The normalised path that was resolved |
| `matchedPathPolicy` | The prefix that won, or `null` when the global options apply |
| `usesGlobalPolicy` | `true` when no path policy matched |
| `effectiveCspModeOverride` | The CSP mode that an endpoint override would force, or `Default` |
| `useCspReportOnly` | The mode the effective options state |
| `removeServerHeader`, `removeXPoweredBy` | Whether `OnStarting` will delete those headers |
| `configuredPathPolicies` | Every prefix that would be considered, longest first |
| `headers` | The header names and values that would be written, with `{nonce}` left as a placeholder |
| `warnings` | The things worth knowing about this configuration |

`warnings` is the part that earns the endpoint its place. It reports, for the resolved policy: that a path policy matched
(so you can see the longest-prefix rule working), that CSP is report-only, that `Server` removal depends on `OnStarting`
and cannot reach a proxy, and that an endpoint override is forcing a mode.

```json
{
  "path": "/api/orders/42",
  "matchedPathPolicy": "/api",
  "usesGlobalPolicy": false,
  "useCspReportOnly": false,
  "headers": {
    "Content-Security-Policy": "default-src 'none'; script-src 'nonce-{nonce}' 'strict-dynamic' https:; …"
  },
  "warnings": [
    "Path policy '/api' matched this preview request. Longest-prefix wins when multiple prefixes overlap."
  ]
}
```

## Using it in a release

- **After a configuration change**, request the endpoint in staging for each area — `/`, `/api/...`, an admin path — and
  diff the response against the previous deploy. A header that disappeared is visible before a scanner finds it.
- **When a scanner disagrees with you**, the `headers` map is the ground truth of what this application sends.
- **When a path policy "does not work"**, `configuredPathPolicies` and `matchedPathPolicy` answer the two questions
  worth asking: was the prefix normalised the way you thought, and did a longer prefix win.

## Protecting it

The endpoint is deliberately unauthenticated, because it is a diagnostic and a diagnostic that needs a token is one nobody
runs. That means **you decide where it may live**:

```csharp
app.MapSafeWebCoreDiagnostics()
    .RequireAuthorization("OperationsOnly");   // or map it only when app.Environment.IsDevelopment()
```

It exposes configuration, not secrets: the policy value, the header names, the prefixes. That is still a map of your
defences, so treat it like a metrics endpoint rather than like a health check. The values it writes are exactly the
values a browser receives on every request, with one difference that matters: `{nonce}` is not substituted, because
there is no request to take a nonce from.

---

# 12. Telemetry: Events and Metrics

Two channels, both opt-in and both additive: **events** push something that happened to your code, **metrics** let a
collector pull counters. Neither can change a response — the dispatch path is written so that a broken consumer cannot
break a request.

## Events

A security event is a record with four fields:

```csharp
public sealed record SecurityEvent
{
    public required SecurityEventType EventType { get; init; }   // CspViolation=1, PathPolicyMatched=2, HeadersApplied=3, Diagnostic=4
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public string? Path { get; init; }
    public IReadOnlyDictionary<string, object?> Properties { get; init; }
}
```

| Event | Emitted when | `Properties` |
| --- | --- | --- |
| `HeadersApplied` | every request the middleware handles | `HasCsp`, `UseReportOnly`, `MatchedPathPolicy` |
| `PathPolicyMatched` | a path policy matched (in addition to `HeadersApplied`) | `MatchedPathPolicy` |
| `CspViolation` | the report endpoint accepted a violation (Chapter 10) | `ViolatedDirective`, `BlockedUri`, `Disposition` |

Write a sink and register it:

```csharp
using SafeWebCore.Abstractions;

public sealed class AuditSink(IAuditWriter writer) : ISecurityEventSink
{
    public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken = default)
    {
        if (securityEvent.EventType == SecurityEventType.CspViolation)
        {
            writer.RecordViolation(securityEvent.Path, securityEvent.Properties);
        }

        return Task.CompletedTask;
    }
}
```

```csharp
builder.Services.AddSafeWebCoreSecurityEventSink<AuditSink>();
```

**A throwing sink is isolated.** The dispatcher materialises the sink sequence once, invokes every sink inside its own
`try`, counts a failure in `SecurityEventSinkFailures` and continues with the next one. That matters because the security
call sites do not await the returned task: an unobserved exception there would be a crash in a background thread much
later. A sink is therefore a *best-effort observer*, never a place to put a security decision.

**The default sink logs one Information line per request.** `LoggingSecurityEventSink` is registered with
`TryAddEnumerable`, so it is present whether or not you add your own. If the volume is not wanted, remove it explicitly
before adding yours:

```csharp
builder.Services.RemoveAll<ISecurityEventSink>();   // Microsoft.Extensions.DependencyInjection.Extensions
builder.Services.AddSafeWebCoreSecurityEventSink<AuditSink>();
```

## Metrics

`SafeWebCoreMetrics` publishes four counters on the meter **`SafeWebCore`**:

| Counter | Instrument name | Meaning |
| --- | --- | --- |
| `HeadersApplied` | `safewebcore.headers_applied_total` | Requests the middleware handled |
| `CspViolations` | `safewebcore.csp_violations_total` | Reports the endpoint accepted |
| `PathPolicyMatches` | `safewebcore.path_policy_matches_total` | Requests that matched a path policy |
| `SecurityEventSinkFailures` | `safewebcore.security_event_sink_failures_total` | Sink invocations that threw and were isolated |

`SafeWebCore.FraudDetection` publishes on its own meter, **`SafeWebCore.FraudDetection`** (Chapter 15):

| Counter | Instrument name |
| --- | --- |
| `FraudAnalyses` | `safewebcore.fraud_analyses_total` |
| `FraudEventsByRisk` | `safewebcore.fraud_events_by_risk_total` (tag `risk_level`) |
| `FraudEventsByVerdict` | `safewebcore.fraud_events_by_verdict_total` (tag `verdict`) |
| `FraudEventSinkFailures` | `safewebcore.fraud_event_sink_failures_total` |

Consume them with any `MeterListener`, or with OpenTelemetry:

```csharp
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddMeter(SafeWebCoreMetrics.MeterName)                 // "SafeWebCore"
        .AddMeter(SafeWebCoreFraudMetrics.MeterName)            // "SafeWebCore.FraudDetection"
        .AddPrometheusExporter());
```

## What to alert on

| Signal | Why it matters |
| --- | --- |
| `headers_applied_total` flat while traffic is not | The middleware is not in the pipeline — a routing or `Use*` order mistake |
| `csp_violations_total` jumps | A deploy added markup the policy blocks; the report says which directive |
| `security_event_sink_failures_total` above zero | An audit or SIEM sink is broken; the headers are still applied |
| `path_policy_matches_total` static on an area you just split | The prefix did not normalise the way you expected (Chapter 8) |

> **Telemetry is not the security control.** The headers protect the browser whether or not anyone collects the counters.
> Metrics make a regression visible early; they do not prevent one.

---

# 13. Custom Policies, Additional Headers and Validation

Three extension points let an application go beyond the typed options without abandoning the guarantees: a custom header
policy, a plain additional header, and the startup validator that keeps both honest.

## A custom policy

`IHeaderPolicy` is one method. It receives the `HttpResponse` while headers can still be written, so it can compute a
value from the request, the endpoint or a service it was constructed with.

```csharp
using SafeWebCore.Abstractions;

public sealed class RequestIdHeaderPolicy : IHeaderPolicy
{
    public void Apply(HttpResponse response)
    {
        var context = response.HttpContext;
        var id = context.TraceIdentifier;

        response.Headers["X-Request-Id"] = id;
    }
}
```

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());
    options.CustomPolicies.Add(new RequestIdHeaderPolicy());
});
```

Policies run after the built-in headers and before the additional headers, which gives a deterministic order:

1. the headers the options enable,
2. `Network-Error-Logging` and `Reporting-Endpoints` when configured,
3. the CSP (`Content-Security-Policy` or `…-Report-Only`),
4. every `AdditionalHeaders` entry,
5. every `CustomPolicies` entry.

A policy that must *replace* a library header should say so in its name and be reviewed as such: the later entries in the
list win, so a custom policy that writes `Content-Security-Policy` after the CSP step overwrites the computed policy,
nonce included.

## An additional header

For a constant header, `AdditionalHeaders` is enough and needs no class:

```csharp
options.AdditionalHeaders =
[
    new AdditionalHeaderOptions { Name = "X-Content-Language", Value = "en" }
];
```

The validator rejects two things about them, both at startup:

- **a duplicate name** (case-insensitive), because the last assignment would win silently;
- **a name the library owns** — `Content-Security-Policy`, `Strict-Transport-Security`, `X-Frame-Options` and the rest of
  the typed set. Assigning the response indexer for one of those overwrites the library value, and for CSP it would drop
  the per-request nonce, which un-authorises every script on the page. `CustomPolicies` is the deliberate escape hatch
  when a header really must be computed.

## The typed builders

Three header values have enough structure to deserve a builder. Each returns a string (or a value record), so it can be
assigned to the matching option.

```csharp
options.ReferrerPolicyValue = new ReferrerPolicyBuilder()
    .StrictOriginWhenCrossOrigin()      // NoReferrer, NoReferrerWhenDowngrade, Origin, OriginWhenCrossOrigin,
    .Build();                          // SameOrigin, StrictOrigin, StrictOriginWhenCrossOrigin, UnsafeUrl

options.PermissionsPolicyValue = new PermissionsPolicyBuilder()
    .Disable(PermissionsFeature.Camera)
    .AllowSelf(PermissionsFeature.Geolocation)
    .Allow(PermissionsFeature.Fullscreen, "'self'", "https://player.example.com")
    .Build();

var crossOrigin = new CrossOriginPolicyBuilder()
    .CoepRequireCorp()                  // or CoepCredentialless
    .CoopSameOrigin()                   // or CoopUnsafeNone, CoopSameOriginAllowPopups
    .CorpSameOrigin()                   // or CorpSameSite, CorpCrossOrigin
    .Build();

options.CoepValue = crossOrigin.Coep;
options.CoopValue = crossOrigin.Coop;
options.CorpValue = crossOrigin.Corp;
```

They exist for the reason presets exist: the three values are the ones people mistype. A builder makes an invalid string
hard to write.

## What the validator checks

`NetSecureHeadersOptionsValidator` runs at startup for the global options **and for every path policy**, and it reports
every problem at once rather than the first:

| Check | Message shape |
| --- | --- |
| `UseCspReportOnly` without `EnableCsp` | "UseCspReportOnly requires EnableCsp to be true. Fix: …" |
| NEL enabled with an empty value / not a JSON object / missing `report_to` or `max_age` | "NelValue must be a JSON object. Fix: …" |
| A path policy with an empty prefix | "Path policy prefix must not be null, empty, or whitespace. Fix: …" |
| Two path policies with the same normalised prefix | "Duplicate path policy prefix '…' is not allowed. …" |
| Two additional headers with the same name | "Duplicate additional header '…' is not allowed. …" |
| An additional header naming a library-owned header | "… is managed by SafeWebCore. Fix: use CustomPolicies …" |
| A reporting endpoint with an empty group, a missing or non-absolute URL, a non-HTTP(S) scheme, or a duplicate group | "… URL must be absolute. Fix: …" |
| The same problems inside a path policy | prefixed with the policy scope, e.g. "Path policy '/api': …" |

Every message names the scope and the fix, because the person reading it is looking at a stack trace in a container log at
the moment a deploy fails.

## Compile-time help

The analyzer package catches the two mistakes that no runtime check can see: registration without
`UseNetSecureHeaders()` (`SWC001`) and a permanently report-only configuration (`SWC002`), plus the two policy smells
(`SWC003` `'unsafe-inline'` without a nonce, `SWC004` an overly broad source). Chapter 17 covers the rules; the point here
(`SWC003` `'unsafe-inline'` without a nonce, `SWC004` an overly broad source, `SWC005`/`SWC007` a weak HSTS value,
`SWC006` a permissive `object-src`, `SWC008` `unsafe-none` COOP, `SWC009` an empty `Permissions-Policy` and `SWC010`
COEP `require-corp` without CORP).
is that the validation story has three layers — the compiler, the startup validator, and the diagnostics endpoint — and
each one answers a different question.

---

# 14. Configuration Binding

Hard-coding a policy in `Program.cs` is fine until operations needs to tighten it without a build. Binding gives the whole
options model to `appsettings.json` (or any `IConfiguration` source), with the same startup validation and the same
defaults.

## The two overloads

```csharp
builder.Services.AddNetSecureHeadersFromConfiguration(builder.Configuration);          // section "NetSecureHeaders"
builder.Services.AddNetSecureHeadersFromConfiguration(builder.Configuration.GetSection("Security:Headers"));
```

```csharp
public static IServiceCollection AddNetSecureHeadersFromConfiguration(
    this IServiceCollection services,
    IConfiguration configuration,
    string sectionName = "NetSecureHeaders");

public static IServiceCollection AddNetSecureHeadersFromConfiguration(
    this IServiceCollection services,
    IConfigurationSection section);
```

Both bind `NetSecureHeadersOptions` with `.Bind(section)` and `.ValidateOnStart()`: a configuration file that cannot work
fails at startup with the same messages as a code configuration (Chapter 5).

## A file that states the policy

```json
{
  "NetSecureHeaders": {
    "EnableHsts": true,
    "HstsValue": "max-age=31536000; includeSubDomains",
    "EnableOriginAgentCluster": true,
    "RemoveXPoweredBy": true,
    "Csp": {
      "DefaultSrc": "'none'",
      "ScriptSrc": "'nonce-{nonce}' 'strict-dynamic' https:",
      "StyleSrc": "'nonce-{nonce}'",
      "ImgSrc": "'self' https: data: https://cdn.example.com",
      "ConnectSrc": "'self' https://api.example.com",
      "FrameAncestors": "'none'",
      "EnableUpgradeInsecureRequests": true
    },
    "ReportingEndpoints": [
      { "Group": "default", "Url": "https://app.example.com/csp-report" }
    ],
    "PathPolicies": [
      {
        "PathPrefix": "/api",
        "Options": {
          "Csp": { "DefaultSrc": "'none'", "FrameAncestors": "'none'" }
        }
      }
    ],
    "AdditionalHeaders": [
      { "Name": "X-Content-Language", "Value": "en" }
    ]
  }
}
```

Three binding details are worth knowing:

- **Lists bind by index** (`ReportingEndpoints:0:Group`), which the array form above produces. A JSON array is the readable
  way to write it; an environment variable or a key-per-line source has to spell the index.
- **`Csp` is a record with init-only properties**, so a partially specified object binds onto a **default-constructed**
  `CspOptions`, not onto the preset's value. If you bind a policy, bind every directive you care about, or accept the
  `CspOptions` defaults for the rest (Chapter 6 lists them).
- **`CustomPolicies` cannot bind.** It is a list of `IHeaderPolicy` instances; a configuration file cannot name a type
  safely. Register those in code after the binding.

## Adjusting after the binding

`AddNetSecureHeadersFromConfiguration` registers the bound options; a later `Configure` callback sees the bound value and
can adjust it, because options configuration callbacks run in registration order.

```csharp
builder.Services.AddNetSecureHeadersFromConfiguration(builder.Configuration);

builder.Services.Configure<NetSecureHeadersOptions>(options =>
{
    options.CustomPolicies.Add(new RequestIdHeaderPolicy());   // code-only extension point
});
```

The reverse order does not work: a `Configure` registered *before* the binding is overwritten by the binding.

## What belongs in configuration, and what does not

| Belongs | Does not belong |
| --- | --- |
| Header toggles and values | A custom policy class (register in code) |
| The CSP directives | A nonce (generated per request) |
| Path prefixes and their policies | The environment decision (use the `ForEnvironment` overloads, Chapter 10) |
| Reporting endpoints | Secrets — the policy is public, but keep internal hostnames out of a shared file |

Because every value here is public by design — a browser receives all of it on every response — configuration binding adds
convenience, not confidentiality. Review an `appsettings.Production.json` change the way you review a code change: it *is*
a change to what the browser is told.

---

# 15. SafeWebCore.FraudDetection

`SafeWebCore.FraudDetection` is an optional companion package: it scores the client behind a request and returns a report
the application can act on. It is a separate package with its own identity and version, and the core library does not
reference it.

## What it evaluates

The detector compares what a client *claims* with what its request *shows*. The signals fall into three groups:

| Group | Examples |
| --- | --- |
| Network and geography | IP address, the country the IP resolves to, expected countries, known travel countries |
| Language and culture | `Accept-Language`, browser languages, system timezone, timezone offset, installed fonts, script support (Cyrillic, Arabic, CJK, Devanagari) |
| Behaviour | request path and method, user agent, headers, request timing, burst rate |
| Pen-test signals | scanner user agents, scanner headers, path probes, an authorisation header that marks an authorised test |

The result is a `FraudReport` with a `SuspicionScore` (0–100), a `RiskScore` (`Low`, `Medium`, `High`, `Critical`,
`Unclassified`), a `FraudVerdict` (`Clean`, `Suspicious`, `HighlySuspicious`, `RegionImpersonation`), a
`RecommendedAction` (`NoAction`, `Monitor`, `StepUpAuthentication`, `BlockRequest`) and the `Triggers` that produced
them. Every mapping fails closed: a verdict the library does not recognise becomes `Unclassified`, not `Low`.

## Registering and calling it

```csharp
using SafeWebCore.FraudDetection.Extensions;

builder.Services.AddSafeWebCoreFraudDetection(options =>
{
    options.EnableGeoCulturalConsistency = true;
    options.EnablePenTestDetection = true;
    options.GeoCulturalConsistency.ExpectedCountries.Add("NL");
    options.PenTestDetection.AuthorizationCheckRecipients.Add("security@example.com");
});
```

```csharp
public sealed class CheckoutEndpoint(IFraudDetector detector)
{
    public IResult Handle(ClientFingerprintData data)
    {
        var report = detector.Analyze(data);

        return report.RecommendedAction switch
        {
            RecommendedAction.BlockRequest => Results.StatusCode(StatusCodes.Status403Forbidden),
            RecommendedAction.StepUpAuthentication => Results.StatusCode(StatusCodes.Status401Unauthorized),
            _ => Results.Ok()
        };
    }
}
```

`ClientFingerprintData` is a record you fill from the request: `IpAddress`, `ResolvedCountryCode`, `AcceptLanguage`,
`UserAgent`, `SystemTimezone`, `TimezoneOffsetMinutes`, `BrowserLanguages`, `FingerprintVisitorId`, the font and script
flags, `InstalledFonts`, `ScreenResolution`, `TenantId`, `RequestMethod`, `RequestPath`, `RequestTimestampUtc` and
`RequestHeaders`. Country resolution is pluggable through `IGeoIpService`; the package does not embed a database.

## Authorised penetration tests

A scanner hitting your site is indistinguishable from an attacker unless it says who it is. The package supports that
explicitly:

```csharp
options.PenTestDetection.AuthorizationHeaderName = "X-PenTest-Authorized";
options.PenTestDetection.AuthorizationHeaderSecret = configuration["PenTest:Secret"];
options.PenTestDetection.SendAuthorizationCheckEmail = true;
options.PenTestDetection.NotificationCooldown = TimeSpan.FromMinutes(10);
```

A request carrying the configured header (and, when a secret is configured, the matching value) returns an authorised
report with `IsAuthorizedPenTest` and `IsDetectionBypassed` set and `SuspicionScore` at zero. An *un*authorised scanner
gets a report and, at most once per cooldown per source, a notification asking whether the test is authorised.

## Notifications stay injectable

This is a design rule of the package, not an implementation detail: **a notification is delivered through an interface you
register**, so an application can plug in its own mail module or route it to a ticket. Nothing is hard-coded, and
notifications are never reduced to a log line.

| Port | Registered with | Purpose |
| --- | --- | --- |
| `IPenTestAuthorizationNotificationSender` | default: logging sender | Delivers "is this test authorised?" |
| `IPenTestAuthorizationNotificationConsumer` | `AddPenTestAuthorizationNotificationConsumer<T>()` | Application-side delivery (queue, ticket, chat) |
| `IPenTestAuthorizationNotificationMailClient` | `AddPenTestAuthorizationNotificationMailClient<T>()` | Mail specifically, with recipients and subject from the options |

The default sender logs; adding a consumer or a mail client gives the notification a real destination without touching the
detector.

## Events, hooks and metrics

| Extension | Effect |
| --- | --- |
| `AddFraudEventSink<T>()` | Every analysis produces an event for your `IFraudEventSink` |
| `AddFraudWebhookSink(...)` | The built-in HTTP sink, for a SIEM or an automation endpoint |

The metrics are the four counters of Chapter 12 on the meter `SafeWebCore.FraudDetection`:
`fraud_analyses_total`, `fraud_events_by_risk_total` (tag `risk_level`), `fraud_events_by_verdict_total` (tag `verdict`)
and `fraud_event_sink_failures_total`. A throwing sink is isolated and counted, exactly as in the core package.

## Operating it

- **Start in monitor mode.** Act on `Monitor` and `StepUpAuthentication` before you act on `BlockRequest`; a scoring model
  that is wrong for your population blocks real customers.
- **Tune the thresholds, not the code.** `MediumSuspicionThreshold`, `HighSuspicionThreshold` and
  `HighInconsistencyThreshold` are options; a change is a configuration deploy.
- **Treat a report as input, not as a verdict.** The report says what it saw and what it recommends; the application
  decides, which is why `Analyze` is synchronous and returns data rather than acting.
- **Watch `risk_level` tag cardinality.** The tag is an enum name, so it is bounded — but a dashboard on it is how you
  notice that a new country or language is suddenly suspicious.

---

# 16. SafeWebCore.JwtBearer

`SafeWebCore.JwtBearer` is a companion package that fixes a specific, expensive incident: a JWT authority with a typo
answers `401` to every request, and nothing in the log says why. The metadata failure is logged at Information level,
below the default filter, so the application looks like it is rejecting tokens rather than failing to reach its identity
provider.

The package wraps the handler instead of replacing it. Your authentication stays what it was; the configuration and the
metadata traffic become observable, and the token validation parameters become explicit.

## Three entry points

```csharp
using SafeWebCore.JwtBearer;

// 1. the authority guard: fail fast, or fail loud, on a broken authority
builder.Services.AddJwtBearerAuthorityValidation(options =>
{
    options.Scheme = "Bearer";
    options.FailFast = true;
    options.RequireSigningKeys = true;
});

// 2. token hardening: the validation parameters an API usually forgets
builder.Services.AddJwtBearerHardening(options =>
{
    options.ValidateAudience = true;
    options.ValidateIssuer = true;
    options.MaximumTokenLifetime = TimeSpan.FromHours(1);
});

// 3. both, in one call
builder.Services.AddSafeWebCoreJwtBearer();
```

## The authority guard

| Option | Default | Meaning |
| --- | --- | --- |
| `Scheme` | the default scheme | Which registered JWT bearer scheme to validate |
| `FailFast` | `false` | Throw at startup instead of logging an Error and continuing |
| `EnforceStaticConfigurationChecks` | `true` | Reject an authority that is not an absolute URI, or a metadata address that cannot be built |
| `RequireSigningKeys` | `true` | Treat "the metadata returned no signing key" as a configuration failure |
| `PeriodicValidationInterval` | `null` | Re-check the authority on an interval while the application runs |

With `FailFast = false` the guard still changes the incident: every metadata retrieval failure is logged at **Error** for a
permanent failure (HTTP 4xx — the typo case) and at **Warning** for a transient one, at most once per refresh interval.
That log line is the difference between "our auth is down" and "the authority URL is misspelled".

With `FailFast = true` a permanent failure stops startup:

```text
InvalidOperationException: The OpenID Connect metadata for 'https://login.example.com/organisations/...'
could not be retrieved (permanent configuration error, HTTP 4xx). Requests would fail closed until this is fixed.
```

That is the setting to use in a deployment you would rather not start than start broken.

## Token hardening

`JwtBearerHardeningOptions` maps onto `TokenValidationParameters`, with defaults chosen for an API:

| Option | Default | Effect |
| --- | --- | --- |
| `RequireSignedTokens` | `true` | An unsigned token is rejected (`alg: none`) |
| `RequireExpirationTime` | `true` | A token without `exp` is rejected |
| `ValidateLifetime` | `true` | Expiry and not-before are enforced |
| `RequireTokenType` | `true` | `typ` must be in `AllowedTokenTypes` (`JWT`, `at+jwt`) |
| `RequireJwtId`, `RequireNotBefore`, `RequireIssuedAt` | `false` | Opt in when your issuer sets them |
| `MaximumClockSkew` | 5 minutes | The tolerance the framework applies |
| `MaximumTokenLifetime` | `null` | Reject a token issued to live longer than this |
| `ValidateIssuer`, `ValidateAudience` | `false` | Turn on, with `ValidIssuers` / `ValidAudiences` |
| `EnableRuntimeMetadataLogging` | `true` | Keep the loud metadata logging at runtime |

`AllowedAlgorithms` is an allow-list: when it is non-empty, a token signed with anything else is rejected. It is empty by
default because the correct list depends on the issuer — and an empty list means "whatever the metadata offers", which is
the framework's own behaviour.

```csharp
builder.Services.AddJwtBearerHardening(options =>
{
    options.AllowedAlgorithms.Add("RS256");
    options.RequireJwtId = true;
    options.MaximumTokenLifetime = TimeSpan.FromMinutes(30);
    options.ValidAudiences.Add("api://orders");
});
```

## What the package needs from you

The package references `Microsoft.AspNetCore.Authentication.JwtBearer` per target — `10.0.15` on `net10.0` and `11.0.0`
on `net11.0` — because each ASP.NET Core major ships for its own runtime. It does not register a scheme: you still call
`AddAuthentication().AddJwtBearer(...)`, and the guard decorates the configuration manager that handler uses.

> **The package is a guard, not a validator.** It never issues, refreshes or revokes a token, and it does not decide
> authorisation. It makes a misconfiguration loud and the validation parameters explicit — which is exactly the part that
> silently goes wrong.

---

# 17. Analyzers and the Testing Package

Two small packages exist so that a mistake is caught before a scanner, a user or an incident finds it: `SafeWebCore.Analyzers`
looks at the code that configures the middleware, and `SafeWebCore.Testing` makes the headers assertable in a unit test.

## SafeWebCore.Analyzers

The analyzer assembly targets `netstandard2.0` — it is loaded into the compiler, not into your application — and reports
ten rules:

| Rule | Severity | Fires when | Fix |
| --- | --- | --- | --- |
| `SWC001` | Warning | A registration method (`AddNetSecureHeaders…`) is called and `UseNetSecureHeaders()` never is | Add the middleware, or remove the registration |
| `SWC002` | Warning | `UseCspReportOnly` is set to `true` without an environment check | Enforce in production, or make the environment decision explicit |
| `SWC003` | Warning | A CSP source contains `'unsafe-inline'` and no nonce | Use `'nonce-{nonce}'` and the Tag Helpers (Chapter 7) |
| `SWC004` | Warning | A CSP source is overly broad (`*`, a bare `https:`, `'unsafe-eval'`, `data:` in `script-src`) | Name the sources the site actually needs |
| `SWC005` | Warning | `HstsValue` sets a `max-age` below one year (31536000 seconds) | Use at least `max-age=31536000`; the Strict A+ preset uses `63072000` |
| `SWC006` | Warning | CSP `object-src` is set to a permissive value instead of `'none'` | Set `object-src` to `'none'` |
| `SWC007` | Warning | `HstsValue` sets a `max-age` but omits `includeSubDomains` | Add `includeSubDomains` (preload requires it) |
| `SWC008` | Warning | `Cross-Origin-Opener-Policy` is explicitly set to `unsafe-none` | Use `same-origin`, or `same-origin-allow-popups` for a popup flow |
| `SWC009` | Warning | `PermissionsPolicyValue` is empty or whitespace, so the header denies nothing | Configure directives or set `EnablePermissionsPolicy = false` |
| `SWC010` | Warning | COEP requires CORP while `EnableCorp` is explicitly disabled (or `CorpValue` cleared) | Re-enable CORP, or relax COEP to `credentialless` |

`SWC001` is the rule that pays for the package. Registration without the middleware is the classic ASP.NET Core mistake:
the services resolve, the application starts, and no header is ever written.

```csharp
builder.Services.AddNetSecureHeadersStrictAPlus();   // SWC001: registration, but UseNetSecureHeaders() is missing

var app = builder.Build();
app.MapGet("/", () => "Hello");
```

The rules are `Warning`, not `Error`, because a codebase may legitimately stage a configuration. In a repository that sets
`TreatWarningsAsErrors` they are errors anyway, which is the intended outcome for an application.

## SafeWebCore.Testing

Header tests are repetitive and easy to write badly — asserting that one header exists, forgetting the other twelve. The
testing package turns the important combinations into one call each:

| Helper | Asserts |
| --- | --- |
| `AssertHasSecurityHeaders()` | The full set the library emits by default is present |
| `AssertHeaderExists(name)` | A specific header is present |
| `AssertHasCspEnforceMode()` | CSP is sent as `Content-Security-Policy` |
| `AssertHasCspReportOnlyMode()` | CSP is sent as `Content-Security-Policy-Report-Only` |
| `AssertHasNonceInCsp()` | The policy carries a `'nonce-…'` source |
| `AssertHasNoNonceInCsp()` | The policy does not |

`TestHostBootstrapExtensions.CreateSafeWebCoreTestHost(...)` builds a host with the middleware wired, optionally with your
own services or options:

```csharp
using SafeWebCore.Testing;

[Fact]
public async Task Api_DoesNotGetBrowserHeaders()
{
    using var host = TestHostBootstrapExtensions.CreateSafeWebCoreTestHost(options =>
    {
        options.ApplyPreset(SecurePresets.Api());
    });
    using var client = host.GetTestClient();

    var response = await client.GetAsync("/api/orders");

    response.AssertHasSecurityHeaders();
    response.AssertHasCspEnforceMode();
    response.AssertHasNoNonceInCsp();
}
```

The assertions live in `SafeWebCore.Testing` because a consumer's test suite should not have to know which twelve headers
the library emits today; the helper does, and it changes when the library does. The package depends on `xunit.v3.assert`,
so it is for **xUnit v3** suites — the same runner this repository uses.

> **Preview status.** `SafeWebCore.Testing` and `SafeWebCore.Analyzers` ship as `1.0.0-preview.N`. They are additive and
> supported, but their API may still change with a preview bump; pin a version and read the release notes when you move.

---

# 18. Architecture and Compatibility

## Layers

The library is layered so that a contract can be read without the machinery behind it:

| Layer | Namespaces and folders | Owns |
| --- | --- | --- |
| Contracts | `Abstractions`, `Options`, `Models`, `Constants`, `Metadata`, `Attributes` | Interfaces, option groups, value records, header names, endpoint metadata |
| Adapters | `Infrastructure`, `Builder`, `TagHelpers` | Implementations behind the ports; the fluent builders |
| Pipeline | `Middleware` | The request filter that writes headers and raises events |
| Composition root | `Extensions` | The only place that registers services and adds middleware; `Presets` is data it consumes |
| Distribution | `SafeWebCore.Analyzers`, `SafeWebCore.Testing` | Build-time diagnostics and test helpers; outside the runtime graph |

Two rules make the layering observable rather than aspirational. **No package references another** (except
`SafeWebCore.Testing` → `SafeWebCore`): shared behaviour is promoted into the core package or deliberately duplicated, never
reached sideways. And **exactly one composition root**: every registration goes through the `Extensions` classes, so a
question about "what gets registered" has one file to read.

## One resolver, two callers

The middleware and the diagnostics endpoint both resolve the effective policy through the same internal resolver
(`PathPolicyResolver`). That is not a convenience; it is the property that makes the preview trustworthy. If the two had
separate copies of the longest-prefix rule, the preview would eventually describe a configuration that is not applied —
and the first person to notice would be the one debugging an incident.

The same idea applies to the nonce: `INonceService` is a port, `NonceService` is the implementation, and the pipeline
depends on the port. A test can substitute a deterministic nonce; an application can substitute a faster generator.

## State and concurrency

- **Options are read once.** The middleware builds its path policies, CSP templates and Reporting-Endpoints values in its
  constructor. Changing `IOptions` at runtime does not change the pipeline; a configuration change is a restart.
- **Nothing per request is shared.** The nonce lives in `HttpContext.Items`; the header dictionary belongs to the response.
  The middleware is safe under concurrent requests by construction, not by locking.
- **Dispatchers isolate failures.** Both the security-event dispatcher and the fraud-event dispatcher invoke each sink
  inside its own `try` and count a failure. A broken observer cannot break a response and cannot stop the next sink.

## The compatibility promise

Normal releases are **100% backward compatible**: additive, opt-in changes only. In practice that means:

| Change | Allowed in a normal release? |
| --- | --- |
| A new option with a safe default | Yes |
| A new overload, a new extension method, a new package | Yes |
| A new directive or header behind an opt-in flag | Yes |
| A changed default value | No |
| A changed preset value or emitted header value | No |
| A removed or renamed public member | No (`RS0037` is a build error) |

The mechanism behind the last row is the **public API baseline**: `PublicAPI.Shipped.txt` in each package lists the surface
that has shipped, `PublicAPI.Unshipped.txt` lists what a release is about to add, and the analyzer makes removing a shipped
symbol a compile error rather than a review finding. A change to a public member is therefore a deliberate, reviewed event
— and a bug in the baseline was a release blocker.

Documented output counts as API: the headers a preset emits, the default values in Chapter 5, the instrument names of
Chapter 12. That is why a preset can grow but not relax.

## Two target frameworks, one surface

The runtime packages ship `lib/net10.0` and `lib/net11.0` with the same public API. A .NET 11 application resolves the build
compiled against .NET 11 (C# 15, the .NET 11 JIT); a .NET 10 application keeps the `net10.0` build, whose dependency floors
are the ones that shipped in 1.8.1. `SafeWebCore.Analyzers` stays `netstandard2.0` because the compiler host loads it, and
the compiler host is not always the runtime you target.

## How the promise is proven

| Gate | What it proves |
| --- | --- |
| `dotnet test` on both target frameworks (380 test runs) | The same behaviour on .NET 10 and .NET 11 |
| `TreatWarningsAsErrors` | No degraded diagnostic ships silently |
| `RS0037` on the public API baseline | No shipped symbol disappeared |
| SonarCloud all-A with zero open issues | The library is not the weakest link in a security review (Chapter 20 mentions the gate; the triage page has the queries) |
| The mutation-testing baseline | The tests fail when the behaviour changes, not only when the code is removed |

> **The compatibility promise is a product decision, not a technical one.** A security middleware is upgraded in place,
> inside applications whose authors are not reading this manual; a silent behaviour change is an incident they did not
> schedule.

---

# 19. Cookbook

Complete recipes for the situations that come up most often. Each one is a whole configuration, not a fragment.

## A site and an API in one application

The site needs a nonce-based policy; the API needs no browser headers at all.

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());

    options.PathPolicies =
    [
        SecurePresets.ApiPath("/api"),
        SecurePresets.ApiPath("/api/files", api => api.EnableCorp = true)
    ];
});

app.UseRouting();
app.UseNetSecureHeaders();
app.MapControllers();
```

## A Blazor Server application with SignalR

The socket needs `connect-src`; everything else stays strict.

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.BlazorWebSocket());
});

app.UseNetSecureHeaders();
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");
```

## A report-only rollout of a stricter policy

Enforce nothing yet, collect what the browser would block.

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.StrictAPlus());
    options.UseCspReportOnly = true;
    options.ReportingEndpoints =
    [
        new ReportingEndpointOptions { Group = "default", Url = "/csp-report" }
    ];
    options.Csp = new CspBuilder().ReportTo("default").Build();
});

app.UseCspReport();          // POST /csp-report → ICspReportSink
app.UseNetSecureHeaders();
```

Swap `UseCspReportOnly` for an `AddNetSecureHeaders…ForEnvironment(builder.Environment)` call when the decision should
follow the environment rather than a flag (Chapter 10).

## A CDN and an analytics host

Name the sources instead of relaxing the policy.

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());

    options.Csp = new CspBuilder()
        .ScriptSrc("'nonce-{nonce}' 'strict-dynamic' https:")
        .StyleSrc("'nonce-{nonce}' https://cdn.example.com")
        .ImgSrc("'self' https://cdn.example.com data:")
        .FontSrc("'self' https://cdn.example.com")
        .ConnectSrc("'self' https://api.example.com https://analytics.example.com")
        .Build();
});
```

## Swagger only in development

The UI's inline script is incompatible with a strict policy, so the policy changes for its path — and only there. There is
no `SwaggerPath` helper: a path policy carries a complete options object, and `SecurePresets.Swagger()` is that object.

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());

    if (builder.Environment.IsDevelopment())
    {
        options.PathPolicies =
        [
            new PathPolicyOptions
            {
                PathPrefix = "/swagger",
                Options = SecurePresets.Swagger()
            }
        ];
    }
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerUI();
}
```

## A health check that nobody grades

```csharp
app.MapGet("/health", () => Results.Ok(new { status = "up" })).SkipNetSecureHeaders();
```

Use it narrowly: a skipped endpoint carries no headers and raises no event (Chapter 9).

## Network Error Logging with a reporting group

```csharp
builder.Services.AddNetSecureHeaders(options =>
{
    options.ApplyPreset(SecurePresets.Mvc());
    options.EnableNel = true;
    options.NelValue = """{"report_to":"default","max_age":2592000}""";
    options.ReportingEndpoints =
    [
        new ReportingEndpointOptions { Group = "default", Url = "https://app.example.com/csp-report" }
    ];
});
```

## A test that proves the shape of the policy

```csharp
using SafeWebCore.Testing;

[Fact]
public async Task Api_IsNotBrowserOriented()
{
    using var host = TestHostBootstrapExtensions.CreateSafeWebCoreTestHost(options =>
        options.ApplyPreset(SecurePresets.Api()));
    using var client = host.GetTestClient();

    var response = await client.GetAsync("/api/orders");

    response.AssertHasSecurityHeaders();
    response.AssertHasNoNonceInCsp();
    response.AssertHeaderExists("X-Frame-Options");
}
```

## Reading the effective policy without a request

```bash
curl -sS "http://localhost:5000/safewebcore/diagnostics?path=/api/orders/42" | jq '.headers'
```

Chapter 11 explains every field the endpoint returns; it is the fastest way to answer "what are we actually sending?".

---

# 20. How This Manual Is Built

The chapters you are reading are Markdown files in `docs/manual/src`. The PDF beside them is generated by a console tool in
`tools/SafeWebCore.Manual`, which you can build and run yourself, and no page is typeset by hand. The tool is not packed
with the library: it is a maintainer utility, and it is described here because its output is the book you are holding.

The design is deliberately small, and the reason is the same reason this library exists: a build that has to be
understood is a build that has to be maintained. SafeWebCore has no PDF reader of its own, so this pipeline does not
pretend to have one — it converts, it prints, and it stops.

## The three stages

| Stage | Reads | Writes | Done by |
| --- | --- | --- | --- |
| Markdown to HTML | `docs/manual/src/*.md`, `manual.css` | one HTML document | `MarkdownConverter`, `SyntaxHighlighter`, `ManualHtml` |
| HTML to pages | that document | a printed PDF | Chrome or Edge, headless |
| Check | the printed PDF | a pass/fail line | `PrintResult` over the file's header and size |

Each stage is one file. `--keep-html` leaves the generated HTML on disk so you can open it in a browser and see exactly
what the printer is given; `--no-print` stops after the HTML is written.

## Markdown to HTML

The converter understands the subset the chapters use and refuses nothing — it treats an unknown construct as a
paragraph — because a chapter is written by hand and reviewed as text, not generated:

- ATX headings (`#` to `####`), each with an anchor that is unique in the book;
- fenced code blocks with a language label, highlighted into class names rather than inline colours;
- pipe tables with a header row;
- single-line blockquotes (the `> **Note.**` callouts);
- flat lists, inline code, bold, italic, links and horizontal rules.

Code fences are highlighted into class names — `k` for a keyword, `s` for a string, `c` for a comment, `m` for a number,
`t` for a type name. Those names are what `manual.css` styles, so the same book can be restyled without touching the
converter. C#, shell, PowerShell, JSON and XML have rule sets; any other fence is escaped and printed without colour.

Anchors are made unique across the whole book, not per chapter, because the contents page and the in-document links
address a heading by its anchor; two chapters with a section called "Overview" must not share one.

## The browser lays out, and nothing else

Chrome is started headless with `--print-to-pdf`, a throwaway profile and `--no-pdf-header-footer`:

```powershell
chrome.exe --headless=new --disable-gpu --disable-extensions --no-pdf-header-footer `
  --run-all-compositor-stages-before-draw --virtual-time-budget=20000 `
  --user-data-dir=<temporary profile> --print-to-pdf=docs\SafeWebCore-Manual-1.10.0.pdf `
  file:///<repository>/docs/manual/build/manual.html
```

`manual.css` does the pagination work: A4 with 17 mm side margins, a cover that fills the first page, a contents page, a
page break before every chapter (`h1 { break-before: page }`), tables that repeat their header, and code blocks that do
not split across pages.

## What this build does not do

- **It does not measure pages, so the contents has no page numbers.** The SharpCorePDF manual can add them because that
  library reads PDFs; SafeWebCore cannot, and a made-up number would be worse than none. The contents lists chapters and
  sections, in order, with working internal links.
- **It does not add a running footer or a PDF outline.** Both would need a PDF post-processing pass over the printed
  file — an edit this library has no surface for.
- **It does not check the prose.** The check proves that a PDF was produced — `%PDF-` header, non-trivial size — not that
  the sentence under a heading is true. A chapter that states a wrong default builds happily and prints the wrong number.
- **It does not run in CI.** The tool is compiled with the rest of the solution, but the book is generated on a machine
  with a browser, before a release, and the release records the document it produced.
- **It is not a general Markdown library.** Nothing in it is shaped for another document.

## Running it

```powershell
dotnet run --project .\tools\SafeWebCore.Manual                          # writes docs/SafeWebCore-Manual-<version>.pdf
dotnet run --project .\tools\SafeWebCore.Manual -- --keep-html          # also keeps docs/manual/build/manual.html
dotnet run --project .\tools\SafeWebCore.Manual -- --no-print           # stop after the HTML
```

| Argument | What it changes |
| --- | --- |
| `--root <path>` | the repository root; found from the tool's location when it is not given |
| `--out <path>` | the file to write; `docs/SafeWebCore-Manual-<version>.pdf` by default |
| `--version <x.y.z>` | the edition the cover states; default read from `src/SafeWebCore/SafeWebCore.csproj` |
| `--keep-html` | keep `docs/manual/build/manual.html` |
| `--no-print` | skip the browser and the PDF |

Chrome or Edge is the only prerequisite beyond the .NET SDK. `SAFEWEBCORE_CHROME` points the printer at a browser
installed somewhere else, and the build fails with a message that says so rather than with a stack trace.

The run prints what it did — chapters, headings, the HTML it wrote, the browser it used, the PDF size and a `check` line
that is `ok` only when the written file starts with a PDF header and is larger than a page of text. A build that silently
lost its output cannot be mistaken for a good one.

---

# 21. Option Reference

Every option, its default, and where it is explained. A value marked **off by default** is opt-in: turning it on changes
what a browser does, so it is never a silent default.

## Header options — `NetSecureHeadersOptions`

| Option | Default | Header |
| --- | --- | --- |
| `EnableHsts` / `HstsValue` | `true` / `max-age=31536000; includeSubDomains; preload` | `Strict-Transport-Security` |
| `EnableXFrameOptions` / `XFrameOptionsValue` | `true` / `DENY` | `X-Frame-Options` |
| `EnableXContentTypeOptions` / `XContentTypeOptionsValue` | `true` / `nosniff` | `X-Content-Type-Options` |
| `EnableReferrerPolicy` / `ReferrerPolicyValue` | `true` / `strict-origin-when-cross-origin` | `Referrer-Policy` |
| `EnablePermissionsPolicy` / `PermissionsPolicyValue` | `true` / `camera=(), microphone=(), geolocation=()` | `Permissions-Policy` |
| `EnableCoep` / `CoepValue` | `true` / `require-corp` | `Cross-Origin-Embedder-Policy` |
| `EnableCoop` / `CoopValue` | `true` / `same-origin` | `Cross-Origin-Opener-Policy` |
| `EnableCorp` / `CorpValue` | `true` / `same-origin` | `Cross-Origin-Resource-Policy` |
| `EnableXDnsPrefetchControl` / `XDnsPrefetchControlValue` | `true` / `off` | `X-DNS-Prefetch-Control` |
| `EnableXPermittedCrossDomainPolicies` / `…Value` | `true` / `none` | `X-Permitted-Cross-Domain-Policies` |
| `EnableOriginAgentCluster` / `OriginAgentClusterValue` | **off** / `?1` | `Origin-Agent-Cluster` |
| `EnableXRobotsTag` / `XRobotsTagValue` | **off** / `noindex, nofollow` | `X-Robots-Tag` |
| `EnableClearSiteData` / `ClearSiteDataValue` | **off** / `"cache", "cookies", "storage"` | `Clear-Site-Data` |
| `RemoveServerHeader` | `true` | deletes `Server` in `OnStarting` |
| `RemoveXPoweredBy` | **off** | deletes `X-Powered-By` in `OnStarting` |
| `EnableNel` / `NelValue` | **off** / empty | `Network-Error-Logging` |
| `EnableCsp` / `UseCspReportOnly` | `true` / `false` | `Content-Security-Policy[-Report-Only]` |

## Collections

| Option | Type | Explained |
| --- | --- | --- |
| `Csp` | `CspOptions` | Chapter 6 |
| `PathPolicies` | `List<PathPolicyOptions>` | Chapter 8 |
| `AdditionalHeaders` | `List<AdditionalHeaderOptions>` | Chapter 13 |
| `ReportingEndpoints` | `List<ReportingEndpointOptions>` | Chapter 10 |
| `CustomPolicies` | `List<IHeaderPolicy>` | Chapter 13 |
| `ApplyPreset(options)`, `Clone()` | — | Chapter 4 |

## CSP directives — `CspOptions`

| Property | Default | Emitted as |
| --- | --- | --- |
| `DefaultSrc` | `'none'` | `default-src` |
| `ScriptSrc` | `'nonce-{nonce}' 'strict-dynamic' https:` | `script-src` |
| `ScriptSrcElem`, `ScriptSrcAttr` | empty | `script-src-elem`, `script-src-attr` |
| `StyleSrc` | `'nonce-{nonce}'` | `style-src` |
| `StyleSrcElem`, `StyleSrcAttr` | empty | `style-src-elem`, `style-src-attr` |
| `ImgSrc` | `'self' https: data:` | `img-src` |
| `FontSrc` | empty | `font-src` |
| `ConnectSrc` | empty | `connect-src` |
| `MediaSrc` | empty | `media-src` |
| `ObjectSrc` | `'none'` | `object-src` |
| `ChildSrc` | empty | `child-src` |
| `FrameSrc` | empty | `frame-src` |
| `WorkerSrc` | empty | `worker-src` |
| `ManifestSrc` | empty | `manifest-src` |
| `FencedFrameSrc` | empty | `fenced-frame-src` |
| `BaseUri` | `'none'` | `base-uri` |
| `Sandbox` | empty | `sandbox` |
| `FormAction` | `'self'` | `form-action` |
| `FrameAncestors` | `'none'` | `frame-ancestors` |
| `RequireTrustedTypesFor` | empty | `require-trusted-types-for` |
| `TrustedTypes` | empty | `trusted-types` |
| `ReportTo` | empty | `report-to` |
| `ReportUri` | empty (obsolete) | `report-uri` |
| `EnableUpgradeInsecureRequests` | `true` | `upgrade-insecure-requests` |
| `EnableBlockAllMixedContent` | **off** (obsolete) | `block-all-mixed-content` |

An empty string is "do not emit this directive". `Build()` produces the header value; the middleware caches it per policy
and substitutes `{nonce}` per request.

## Path policies — `PathPolicyOptions`

| Property | Default | Notes |
| --- | --- | --- |
| `PathPrefix` | empty | Normalised with a leading slash; an empty value fails validation |
| `Options` | `new()` | A complete `NetSecureHeadersOptions`, not a delta |

## Additional headers and reporting endpoints

| Type | Property | Notes |
| --- | --- | --- |
| `AdditionalHeaderOptions` | `Name`, `Value` | A duplicate name or a library-owned name fails validation |
| `ReportingEndpointOptions` | `Group`, `Url` | The URL must be absolute HTTP(S); the group must be unique |

## Fraud detection — `FraudDetectionOptions`

| Option | Default |
| --- | --- |
| `EnableWesternImpersonation` | `true` (legacy detector) |
| `EnableGeoCulturalConsistency` | **off** |
| `EnablePenTestDetection` | `true` |
| `WesternImpersonation` | `WesternDetectorOptions` defaults |
| `GeoCulturalConsistency` | `GeoCulturalConsistencyOptions` defaults (`MediumSuspicionThreshold` 30, `HighSuspicionThreshold` 65, `HighInconsistencyThreshold` 85, travel mode and device fingerprinting on) |
| `PenTestDetection` | `PenTestDetectionOptions` defaults (`X-PenTest-Authorized`, burst 30 requests per 15 s, scanner score 60, notification cooldown 10 min) |

The configuration section name is `SafeWebCore:FraudDetection` (`FraudDetectionOptions.DefaultSectionName`).

## JWT bearer

| `JwtAuthorityValidationOptions` | Default |
| --- | --- |
| `Scheme` | the default scheme |
| `FailFast` | `false` |
| `EnforceStaticConfigurationChecks` | `true` |
| `RequireSigningKeys` | `true` |
| `PeriodicValidationInterval` | `null` |

| `JwtBearerHardeningOptions` | Default |
| --- | --- |
| `RequireSignedTokens`, `RequireExpirationTime`, `ValidateLifetime`, `RequireTokenType` | `true` |
| `RequireJwtId`, `RequireNotBefore`, `RequireIssuedAt` | `false` |
| `MaximumClockSkew` | 5 minutes |
| `MaximumTokenLifetime` | `null` |
| `ValidateIssuer`, `ValidateAudience` | `false` |
| `EnableRuntimeMetadataLogging` | `true` |
| `AllowedTokenTypes` | `JWT`, `at+jwt` |
| `AllowedAlgorithms`, `ValidIssuers`, `ValidAudiences` | empty |

## Request blocking — `RequestBlockingOptions`

Section `SafeWebCore:RequestBlocking`. Explained in Chapter 22.

| Option | Default | Meaning |
| --- | --- | --- |
| `Enabled` | `true` | Keep the registration, disable the rules |
| `AllowedCountries` / `BlockedCountries` | empty | ISO 3166-1 alpha-2 allow-list / deny-list |
| `BlockUnknownCountry` | `false` | Reject requests whose country cannot be resolved |
| `AllowedIpAddresses` / `AllowedIpRanges` | empty | Unconditional bypass |
| `BlockedIpAddresses` / `BlockedIpRanges` | empty | Addresses and CIDR ranges to reject |
| `BlockedUserAgentTokens` | empty | Case-insensitive user-agent fragments |
| `BlockedPathPatterns` | empty | Wildcard paths (`*`, `?`) |
| `ExcludedPaths` | empty | Path prefixes that are never blocked |
| `CountryHeaderName` | empty | Edge country header, trusted only from `TrustedProxyIpRanges` |
| `ClientIpHeaderName` | empty | Edge client-IP header, trusted only from `TrustedProxyIpRanges` |
| `TrustedProxyIpRanges` | empty | CIDR ranges whose headers are believed |
| `StatusCode` | `403` | Status returned for every blocked request |
| `ResponseBody` | `null` | Plain-text body, placeholders allowed |
| `UseHtmlPageForBrowsers` | **off** | Serve a page to browsers; machines keep only the status code |
| `HtmlPageBody` | `null` | The page; `null` means the built-in page |
| `HtmlContentType` | `text/html; charset=utf-8` | Content type of the page |
| `EmitBlockReasonHeader` | **off** | Add `X-SafeWebCore-Blocked: <reason>` |
| `LogBlockedRequests` | `true` | Dispatch blocked requests to the sinks |

| `AutoBanOptions` | Default |
| --- | --- |
| `Enabled` | **off** |
| `Threshold` / `Window` / `BanDuration` | `10` / `00:05:00` / `00:30:00` |
| `CountBlockedRequests` / `CountSuspiciousStatusCodes` | `true` / **off** |
| `SuspiciousStatusCodes` | `401`, `403`, `404` |

| Helper | Effect |
| --- | --- |
| `AllowOnlyNetherlands()`, `AllowOnlyBenelux()`, `AllowOnlyEuropeanUnion()` | Replace `AllowedCountries` with a preset |
| `BlockCountries(...)`, `BlockIpRanges(...)`, `BlockIpAddresses(...)` | Append a rule |
| `BlockUserAgentTokens(...)`, `BlockPaths(...)`, `ExcludePaths(...)` | Append a rule |
| `AllowIpAddresses(...)`, `AllowIpRanges(...)` | Append a bypass |
| `UseCountryHeader(header, ranges...)`, `UseClientIpHeader(header, ranges...)` | Header plus trusted proxies in one call |
| `UseBlockedHtmlPage(title, message, contactUrl?)`, `UseBlockedHtmlPageFromFile(path)` | Enable and build the browser page |

## Fraud ban bridge — `FraudBanBridgeOptions`

Section `SafeWebCore:FraudDetection:RequestBlocking`. Explained in Chapter 22.

| Option | Default | Meaning |
| --- | --- | --- |
| `Enabled` | `true` | Keep the registration, disable all bans |
| `BanDuration` | `01:00:00` | How long a banned address stays banned |
| `BanOnBlockRequest` | `true` | Ban when the detector recommends `BlockRequest` |
| `MinimumRiskLevel` | `null` (off) | Also ban at this `RiskLevel` or higher |
| `BanDetectedScanners` | `true` | Ban when the scanner/pen-test heuristics fired |
| `MinimumSuspicionScore` | `0` (off) | Also ban at this suspicion score or higher |
| `SkipAuthorizedPenTests` | `true` | Never ban an authorized pen test or a bypassed detection |

## Redis ban store — `RedisBanStoreOptions`

Section `SafeWebCore:RequestBlocking:Redis`. Explained in Chapter 23.

| Option | Default | Meaning |
| --- | --- | --- |
| `KeyPrefix` | `safewebcore:blocking:` | Key space shared by every site; must not be empty |
| `LocalCacheDuration` | `00:00:02` | In-process decision cache; `00:00:00` reads Redis per request, maximum 5 minutes |
| `Database` | `null` | Redis database index; `null` uses the connection default |
| `MaxCachedAddresses` | `10000` | Bound of the local cache |
| `FailOpen` | `true` | Redis failure allows traffic (`true`) or surfaces (`false`); one warning per 30 seconds |

## Diagnostics and registration

| API | Default |
| --- | --- |
| `MapSafeWebCoreDiagnostics(pattern)` | `/safewebcore/diagnostics` |
| `UseCspReport()` | `POST /csp-report` |
| `AddNetSecureHeadersFromConfiguration(config)` | section `NetSecureHeaders` |
| `NetSecureHeaders.CspNonceKey` | `CspNonce` |
| `NonceService.NonceLength` | `44` characters (32 random bytes, base64) |

> **A default is a promise.** Changing one of the values in this chapter is a breaking change, not a tuning decision; the
> compatibility rules of Chapter 18 apply to this page exactly as they apply to a method signature.

---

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
builder.Services.AddSafeWebCoreRequestBlockingRedisStore("redis.internal:6379,abortConnect=false");
```

Site A writes `ban:{ip}`; site B reads it and rejects the next request (reason `AutoBan`) without analysing anything
itself, and the auto-ban hit counter is shared too. Chapter 23 covers the store in full: keys, options, the local cache,
the fail-open policy and cluster operations.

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

---

# 23. SafeWebCore.RequestBlocking.Redis

Chapter 22 ends with a limitation: the default `InMemoryIpBanStore` lives in one process. Behind a load balancer that
means every instance keeps its own ban list, and across several sites every site has to detect the same attacker on its
own. This chapter is the companion package that removes that limitation: the ban list and the auto-ban counter move into
Redis, so the cluster makes **one** decision.

```bash
dotnet add package SafeWebCore.RequestBlocking.Redis
```

## Why a shared store, and not a shared rule

A rule is a statement about traffic ("only the Netherlands"); a ban is a statement about a **client**. Rules can be
evaluated anywhere, so every instance can apply them independently. A ban cannot: the moment site A decides that
`203.0.113.7` is hostile, that knowledge exists in exactly one place. Copying it per process means site B has to spend
its own requests, its own analysis and its own time to reach the same conclusion — if it reaches it at all before the
attacker finds an endpoint that answers.

One shared key space fixes both halves of the problem:

- **The decision is shared.** Site A writes `ban:{ip}`; site B reads it and rejects the next request without
  re-analysing anything.
- **The evidence is shared.** The auto-ban counter (`hits:{ip}`) is the same key on every site, so noise against site A
  counts towards the threshold on site B. An attacker who spreads a scan over five sites reaches the threshold five
  times faster.

## Registration

```csharp
using SafeWebCore.RequestBlocking.Extensions;
using SafeWebCore.RequestBlocking.Redis.Extensions;

builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.AllowOnlyNetherlands();
    o.AutoBan.Enabled = true;
    o.AutoBan.Threshold = 10;
    o.AutoBan.BanDuration = TimeSpan.FromHours(1);
});

// Same prefix and database on every site in the cluster.
builder.Services.AddSafeWebCoreRequestBlockingRedisStore("redis.internal:6380,ssl=true,abortConnect=false");

app.UseSafeWebCoreRequestBlocking();
```

| Overload | Use it when |
| --- | --- |
| `AddSafeWebCoreRequestBlockingRedisStore()` | You already registered an `IConnectionMultiplexer` (recommended: share it with your cache and session code) |
| `AddSafeWebCoreRequestBlockingRedisStore("…")` | The package may own the connection; it is opened lazily on first use |
| `AddSafeWebCoreRequestBlockingRedisStore(o => …)` | Configure the store and use the registered connection |
| `AddSafeWebCoreRequestBlockingRedisStore(configuration)` | Bind the store options from `SafeWebCore:RequestBlocking:Redis` |

Every overload **replaces** the store registered by `AddSafeWebCoreRequestBlocking`, so the order of the two calls does
not matter. The store is a singleton, and the `IConnectionMultiplexer` is registered as a singleton when you pass a
configuration string.

## The shared key space

Two keys per address, both with a time to live:

| Key | Written by | TTL | Read by |
| --- | --- | --- | --- |
| `{prefix}ban:{ip}` | `Ban(…)`, the auto-ban threshold, the fraud bridge | `BanDuration` | `IsBanned(…)` on every site |
| `{prefix}hits:{ip}` | `RecordSuspiciousHit(…)` | `AutoBan.Window` | The next `RecordSuspiciousHit` |

The counter is incremented and given its expiry in **one** Lua script:

```lua
local current = redis.call('INCR', KEYS[1])
if current == 1 then
  redis.call('PEXPIRE', KEYS[1], ARGV[1])
end
return current
```

That matters in a cluster: two instances incrementing at the same moment cannot leave a counter without an expiry, and
the read-modify-write never races. The ban itself is a plain `SET … PX`, so a second site writing the same ban is
harmless. `Unban(…)` deletes both keys.

Addresses are normalised before they become part of a key: an IPv4-mapped IPv6 address (`::ffff:203.0.113.7`) uses the
IPv4 key, so a client cannot dodge a ban by changing address family.

## One ban, two sites: the timeline

| Time | Site A | Site B | Redis |
| --- | --- | --- | --- |
| T+0 | scanner hits `/wp-admin`, blocked with `UserAgent` | — | `hits:{ip}` = 1 |
| T+30s | nine more hits | — | `hits:{ip}` = 10, then `ban:{ip}` (1 hour), hits deleted |
| T+31s | next request: `403`, reason `AutoBan` | next request: **`403`, reason `AutoBan`** | `ban:{ip}` exists |
| T+1h | ban expires by TTL | ban expires by TTL | both keys gone |

Site B never analysed the request: it read the decision site A already made. If site B has `UseHtmlPageForBrowsers`
enabled, its browser clients get the page while API calls still get the status code — the response shape stays a
per-site decision, only the ban is shared.

## Options — `RedisBanStoreOptions`

Section `SafeWebCore:RequestBlocking:Redis`.

| Option | Default | Meaning |
| --- | --- | --- |
| `KeyPrefix` | `safewebcore:blocking:` | The key space shared by every site. Must not be empty. |
| `LocalCacheDuration` | `00:00:02` | How long a decision is cached in this process. `00:00:00` reads Redis per request. Maximum five minutes. |
| `Database` | `null` | Redis database index; `null` uses the connection's default database. |
| `MaxCachedAddresses` | `10000` | Bound of the local cache. At the cap, expired entries are pruned; new decisions are not cached rather than growing without limit. |
| `FailOpen` | `true` | Whether a Redis failure allows traffic (`true`) or surfaces (`false`). |

```json
{
  "SafeWebCore": {
    "RequestBlocking": {
      "Redis": {
        "KeyPrefix": "safewebcore:blocking:",
        "LocalCacheDuration": "00:00:02",
        "Database": 0,
        "FailOpen": true
      }
    }
  }
}
```

Validation runs at startup: an empty prefix (which would write bare keys into your database), a cache window outside
0–5 minutes, a negative database index or a cache size below one stops the application instead of being discovered
during an incident.

## The local cache, and what it costs

`IsBanned` is called for every request while the auto-ban is enabled. Going to Redis each time would add a round trip to
the hot path, so the store caches each decision for `LocalCacheDuration` — two seconds by default.

| `LocalCacheDuration` | Redis calls | Cross-site propagation |
| --- | --- | --- |
| `00:00:00` | one per request | immediate |
| `00:00:02` (default) | one per address per two seconds | within two seconds |
| `00:00:30` | one per address per 30 seconds | within 30 seconds |

Two seconds is the balance this chapter recommends: a brute-force or scanner run produces far more than one request per
two seconds, so the cache removes almost all Redis traffic while an attacker still hits the shared ban within the first
seconds. Sites with little traffic and a latency budget can set it to zero; sites that must never block on Redis can
raise it. Writes are never cached: `Ban`, a threshold hit and `Unban` update the shared state **and** the local entry
immediately, so an operator who releases an address does not wait for the cache.

## When Redis is unavailable

Redis is an availability dependency the moment it holds the ban list, so the store has an explicit policy:

| `FailOpen` | Behaviour on a Redis timeout or connection failure |
| --- | --- |
| `true` (default) | The decision is "not banned", the request continues, and one `Warning` (EventId 5001) is logged per 30 seconds. Your site keeps serving; you lose the shared ban until Redis returns. |
| `false` | The failure surfaces (`RedisTimeoutException` / `RedisConnectionException`), the request fails, and the shared ban stays authoritative. Choose this only when failing closed is the lesser risk. |

Only Redis failures are isolated: `RedisException`, `TimeoutException` and `ObjectDisposedException`. Any other
exception is a bug in the store or the backend and always surfaces — the policy is not a blanket `catch`.

## Production notes

- **One namespace per environment.** `safewebcore:blocking:` in production and `safewebcore:blocking:staging:` in
  staging. Sharing a prefix across environments means a staging test bans production visitors.
- **One connection per process.** `IConnectionMultiplexer` is thread-safe and pools connections; register it once and
  let the cache, session and blocking code share it.
- **Managed Redis, Sentinel, cluster.** Pass the provider's connection string with `ssl=true` and
  `abortConnect=false`; the latter lets the application start before Redis is reachable, which is what a rolling deploy
  needs. The store uses a single database index, and the keys of one address land on one shard in a Redis Cluster, so no
  cross-slot operations are involved.
- **Memory is small and bounded.** Two keys per attacking address, each with a TTL: a 100,000-address scan leaves a few
  megabytes that disappear as the TTLs expire. Nothing needs a manual clean-up.
- **Latency.** One `EXISTS` (or `INCR` on a hit) per address per cache window, on an in-memory database — typically well
  under a millisecond inside the same network. Measure it like any other dependency.
- **The fraud bridge composes with it.** `SafeWebCore.FraudDetection.RequestBlocking` calls `IIpBanStore.Ban`, so a
  fraud verdict on site A is a ban on site B with no extra configuration.

## Operating it

```bash
# Who is banned right now (cluster-wide)?
redis-cli --scan --pattern 'safewebcore:blocking:ban:*' | head -20

# How long does one address still have?
redis-cli TTL 'safewebcore:blocking:ban:203.0.113.7'

# Release one address without waiting for the TTL
redis-cli DEL 'safewebcore:blocking:ban:203.0.113.7'
```

The same operations exist in code through `IIpBanStore.Unban(ipAddress)`, which is what an admin endpoint or a support
runbook calls. A ban written by the fraud bridge and a ban written by the auto-ban are indistinguishable in Redis, which
is intentional: operators release an address, not a feature.

## When not to use this package

- **One instance, one site.** `InMemoryIpBanStore` is faster (no network) and needs no infrastructure.
- **No Redis in the stack.** Adding Redis only for bans means adding a stateful dependency to your availability budget;
  an edge WAF with its own ban list may be the better answer.
- **You need geographic distribution with local writes.** Redis replication is asynchronous; a ban written in eu-west
  may take a moment to reach us-east. For most attack traffic that is fine, but do not build a hard consistency
  guarantee on it.

**A default is a promise.** The defaults in this chapter — the prefix, the two-second cache, fail-open — are part of the
compatibility contract described in Chapter 18. Changing them is a breaking change, not a tuning decision.
