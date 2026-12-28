# SafeWebCore — Project Catalog

Complete inventory of every project in this repository: purpose, target framework, dependencies, packaging status, and how it fits the product.

**Last audited:** 2026-07-25  
**Solution file:** `SafeWebCore.slnx`  
**SDK:** .NET 11 (`11.0.100` verified locally)  
**Target frameworks:** `net10.0` + `net11.0` for every runtime library, test suite and example; `netstandard2.0` for `SafeWebCore.Analyzers` (Roslyn analyzer convention)

---

## Solution layout

```text
SafeWebCore/
├── src/                          # Shipable libraries
│   ├── SafeWebCore/              # Core security-headers middleware (NuGet)
│   ├── SafeWebCore.FraudDetection/  # Optional fraud module (NuGet candidate)
│   ├── SafeWebCore.JwtBearer/    # Optional JWT authority validation + hardening module (NuGet)
│   ├── SafeWebCore.RequestBlocking/  # Optional request blocking: country/IP/UA/path rules + auto-ban (NuGet)
│   ├── SafeWebCore.RequestBlocking.Redis/  # Redis IIpBanStore: shared bans and counters across sites (NuGet)
│   ├── SafeWebCore.FraudDetection.RequestBlocking/  # Bridge: a fraud verdict bans the address in IIpBanStore (NuGet)

│   ├── SafeWebCore.Analyzers/    # Roslyn analyzers (NuGet preview candidate)
│   └── SafeWebCore.Testing/      # Test helpers (NuGet preview candidate)
├── tests/                        # Unit / integration tests
│   ├── SafeWebCore.Tests/
│   ├── SafeWebCore.FraudDetection.Tests/
│   ├── SafeWebCore.JwtBearer.Tests/
│   ├── SafeWebCore.Analyzers.Tests/
│   ├── SafeWebCore.Testing.Tests/
│   ├── SafeWebCore.RequestBlocking.Tests/
│   ├── SafeWebCore.RequestBlocking.Redis.Tests/
│   └── SafeWebCore.FraudDetection.RequestBlocking.Tests/
├── examples/                     # Runnable sample apps (not packed)
│   ├── MinimalApi/
│   ├── MvcApp/
│   ├── ApiService/
│   ├── FraudDetectionDemo/
│   ├── JwtBearerDemo/
│   └── RequestBlockingDemo/
├── benchmarks/                   # BenchmarkDotNet suites (not packed)
│   └── SafeWebCore.Benchmarks/
├── docs/                         # Product + contributor documentation
├── artifacts/                    # Local pack output
└── SafeWebCore.slnx              # Primary solution
```

### Projects currently in `SafeWebCore.slnx`

| Project | Path |
|---------|------|
| SafeWebCore | `src/SafeWebCore/SafeWebCore.csproj` |
| SafeWebCore.FraudDetection | `src/SafeWebCore.FraudDetection/SafeWebCore.FraudDetection.csproj` |
| SafeWebCore.JwtBearer | `src/SafeWebCore.JwtBearer/SafeWebCore.JwtBearer.csproj` |
| SafeWebCore.RequestBlocking | `src/SafeWebCore.RequestBlocking/SafeWebCore.RequestBlocking.csproj` |
| SafeWebCore.RequestBlocking.Redis | `src/SafeWebCore.RequestBlocking.Redis/SafeWebCore.RequestBlocking.Redis.csproj` |
| SafeWebCore.FraudDetection.RequestBlocking | `src/SafeWebCore.FraudDetection.RequestBlocking/SafeWebCore.FraudDetection.RequestBlocking.csproj` |
| SafeWebCore.Analyzers | `src/SafeWebCore.Analyzers/SafeWebCore.Analyzers.csproj` |
| SafeWebCore.Testing | `src/SafeWebCore.Testing/SafeWebCore.Testing.csproj` |
| SafeWebCore.Tests | `tests/SafeWebCore.Tests/SafeWebCore.Tests.csproj` |
| SafeWebCore.FraudDetection.Tests | `tests/SafeWebCore.FraudDetection.Tests/SafeWebCore.FraudDetection.Tests.csproj` |
| SafeWebCore.JwtBearer.Tests | `tests/SafeWebCore.JwtBearer.Tests/SafeWebCore.JwtBearer.Tests.csproj` |
| SafeWebCore.Analyzers.Tests | `tests/SafeWebCore.Analyzers.Tests/SafeWebCore.Analyzers.Tests.csproj` |
| SafeWebCore.Testing.Tests | `tests/SafeWebCore.Testing.Tests/SafeWebCore.Testing.Tests.csproj` |
| SafeWebCore.RequestBlocking.Tests | `tests/SafeWebCore.RequestBlocking.Tests/SafeWebCore.RequestBlocking.Tests.csproj` |
| SafeWebCore.RequestBlocking.Redis.Tests | `tests/SafeWebCore.RequestBlocking.Redis.Tests/SafeWebCore.RequestBlocking.Redis.Tests.csproj` |
| SafeWebCore.FraudDetection.RequestBlocking.Tests | `tests/SafeWebCore.FraudDetection.RequestBlocking.Tests/SafeWebCore.FraudDetection.RequestBlocking.Tests.csproj` |
| SafeWebCore.Benchmarks | `benchmarks/SafeWebCore.Benchmarks/SafeWebCore.Benchmarks.csproj` |
| MinimalApi | `examples/MinimalApi/MinimalApi.csproj` |
| MvcApp | `examples/MvcApp/MvcApp.csproj` |
| ApiService | `examples/ApiService/ApiService.csproj` |
| FraudDetectionDemo | `examples/FraudDetectionDemo/FraudDetectionDemo.csproj` |
| JwtBearerDemo | `examples/JwtBearerDemo/JwtBearerDemo.csproj` |
| RequestBlockingDemo | `examples/RequestBlockingDemo/RequestBlockingDemo.csproj` |

---

## Shared build defaults

From root `Directory.Build.props` (applies to all projects unless overridden):

| Setting | Value |
|---------|--------|
| `LangVersion` | `preview` |
| `Nullable` | `enable` |
| `ImplicitUsings` | `enable` |
| `TreatWarningsAsErrors` | `true` |
| `AnalysisLevel` | `latest-recommended` |

Coding standards are further enforced by `.editorconfig`.

---

# Library projects (`src/`)

## 1. SafeWebCore

| Attribute | Value |
|-----------|--------|
| **Path** | `src/SafeWebCore/` |
| **PackageId** | `SafeWebCore` |
| **Version (csproj)** | `1.12.0` |
| **TFM** | `net10.0` + `net11.0` |
| **IsPackable** | Yes (default) |
| **Published on nuget.org** | Yes — `1.0.0` … `1.3.5` |
| **Symbols** | Yes (`snupkg`) |
| **Package readme** | Root `PACKAGE.md` |
| **Icon** | Root `icon.png` |
| **License** | MIT |
| **Source files** | ~40 C# files |
| **Public API baseline** | `PublicAPI.Shipped.txt` (~430) + `PublicAPI.Unshipped.txt` (~11) |

### Purpose

Lightweight, high-performance ASP.NET Core middleware that emits security headers targeting an **A+** grade on [securityheaders.com](https://securityheaders.com). Zero-config Strict A+ preset plus full custom configuration.

### Primary responsibilities

- Middleware pipeline integration (`UseNetSecureHeaders`)
- Service registration presets (`AddNetSecureHeaders*`)
- CSP Level 3 + Level 4-ready fluent builder and options
- Per-request cryptographic nonces + Razor TagHelpers
- Path-based policies and endpoint metadata overrides
- CSP violation reporting (`/csp-report`)
- Optional diagnostics endpoint, metrics, and security event sinks
- Startup options validation with actionable error messages

### Key namespaces / areas

| Area | Namespace / folder | Highlights |
|------|--------------------|------------|
| Middleware | `SafeWebCore.Middleware` | `NetSecureHeadersMiddleware` |
| Registration | `SafeWebCore.Extensions` | `AddNetSecureHeaders*`, `UseNetSecureHeaders`, env helpers, diagnostics map |
| Options | `SafeWebCore.Options` | `NetSecureHeadersOptions`, `CspOptions`, path/reporting/additional headers |
| Builders | `SafeWebCore.Builder` | `CspBuilder`, `ReferrerPolicyBuilder`, `PermissionsPolicyBuilder`, CO* builders |
| Presets | `SafeWebCore.Presets` | `StrictAPlus`, `Api`, `Mvc`, `Blazor`, `SpaReverseProxy` |
| CSP report | `SafeWebCore.Infrastructure` | `CspReportMiddleware`, sinks, validators, metrics |
| TagHelpers | `SafeWebCore.TagHelpers` | Script/style nonce injection |
| Attributes | `SafeWebCore.Attributes` | `[CspNonce]`, `[SkipNetSecureHeaders]`, CSP mode |
| Abstractions | `SafeWebCore.Abstractions` | `IHeaderPolicy`, `ICspReportSink`, `ISecurityEventSink` |

### Dependencies

- Framework reference: `Microsoft.AspNetCore.App`
- Build-only: `Microsoft.CodeAnalysis.PublicApiAnalyzers` `5.6.0` (`PrivateAssets=All`)

### Consumers

- All three example apps
- `SafeWebCore.Testing` (project reference)
- `SafeWebCore.Benchmarks` (project reference)
- `SafeWebCore.Tests`

### Documentation

- Root: `README.md`, `PACKAGE.md`, `CHANGELOG.md`
- Guides: `docs/getting-started.md`, `security-headers.md`, `csp-configuration.md`, `presets.md`, `advanced-configuration.md`
- Recipes: `docs/recipes/*`

### Version reality check

The **published** package identity is **1.7.0**. The workspace carries **1.8.0** — the four implementation-pending architecture rules (event-sink isolation, fail-closed fraud verdicts, the header-ownership guard) plus the two sink-failure counters — dated `[1.8.0] — 2026-09-27` in `CHANGELOG.md` and not yet on nuget.org. The earlier **1.4+ / 1.6 / 1.7** work (config binding, environment helpers, diagnostics, metrics, presets) is published, and `SafeWebCore.Analyzers` and `SafeWebCore.Testing` shipped as `1.0.0-preview.1`. Do not treat workspace HEAD as identical to nuget.org 1.7.0; read `CHANGELOG.md` for which dated section a change belongs to.

---

## 2. SafeWebCore.FraudDetection

| Attribute | Value |
|-----------|--------|
| **Path** | `src/SafeWebCore.FraudDetection/` |
| **PackageId** | `SafeWebCore.FraudDetection` |
| **Version (csproj)** | `1.2.0` |
| **TFM** | `net10.0` + `net11.0` |
| **IsPackable** | Yes |
| **Published on nuget.org** | **No** (404 as of audit) |
| **Symbols** | Not configured (`IncludeSymbols` not set) |
| **Package readme** | `src/SafeWebCore.FraudDetection/README.md` |
| **Icon** | None |
| **License** | MIT |
| **Source files** | ~36 C# files |
| **Public API baseline** | Shipped ~252 + Unshipped ~49 |

### Purpose

Optional advanced fraud-detection module. Analyzes client fingerprints for geo-cultural inconsistency, legacy Western-impersonation signals, and pen-test / scanner traffic. Fully additive; SafeWebCore core does not depend on it.

### Primary responsibilities

- `IFraudDetector.Analyze(ClientFingerprintData)` → `FraudReport`
- Neutral geo-cultural consistency detector (recommended)
- Legacy Western impersonation detector (kept for compatibility)
- Pen-test authorization bypass + notification pipeline
- Options pattern + optional DB-backed `IFraudDetectionConfigurationStore`
- Optional geo-IP enrichment via `IGeoIpService`
- Fraud event sinks (`IFraudEventSink`), logging sink, webhook sink
- Opt-in metrics (`SafeWebCore.FraudDetection` meter)

### Key namespaces / areas

| Area | Folder | Highlights |
|------|--------|------------|
| Abstractions | `Abstractions/` | Detector, sinks, geo-IP, config store, pen-test notify contracts |
| Detection | `Detection/` | Geo + Western detectors, scorer, travel-mode evaluator |
| Models | `Models/` | Fingerprint, report, verdict, risk score/level, triggers |
| Options | `Options/` | Fraud, geo-cultural, Western, pen-test options |
| Extensions | `Extensions/` | DI registration, fingerprint enrichment, webhook helper |
| Infrastructure | `Infrastructure/` | Options resolver/validator, dispatchers, metrics, sinks |

### Dependencies

- Framework reference: `Microsoft.AspNetCore.App`
- Build-only: `Microsoft.CodeAnalysis.PublicApiAnalyzers` `5.6.0`
- **No** project reference to `SafeWebCore` (intentionally decoupled)

### Package readiness notes

- README is thorough and packable
- Missing: package icon, symbol package, `PackageReleaseNotes`, SourceLink flags (present on core)
- First public release candidate at `1.0.0` once docs/versioning/release checklist are finalized

### Consumers

- `SafeWebCore.FraudDetection.Tests`
- End applications that opt in via registration helpers (no examples in repo yet)

### Documentation

- Package README: `src/SafeWebCore.FraudDetection/README.md`
- Roadmap fraud epics: `docs/roadmap.md` (v1.6)


---

## 3. SafeWebCore.Analyzers

| Attribute | Value |
|-----------|--------|
| **Path** | `src/SafeWebCore.Analyzers/` |
| **PackageId** | `SafeWebCore.Analyzers` |
| **Version (csproj)** | `1.0.0-preview.3` |
| **TFM** | `netstandard2.0` (Roslyn analyzer convention) |
| **IsPackable** | Yes (`IncludeBuildOutput=false`, analyzer DLL under `analyzers/dotnet/cs`) |
| **Published on nuget.org** | **No** |
| **Package readme** | `src/SafeWebCore.Analyzers/README.md` |
| **Icon** | None |
| **License** | MIT |
| **Source files** | 5 C# files |

### Purpose

Roslyn analyzers that catch common SafeWebCore integration mistakes at **build time**. Additive and opt-in; does not change runtime behavior.

### Rules (current)

| Id | Summary |
|----|---------|
| **SWC001** | Services registered without `UseNetSecureHeaders()` |
| **SWC002** | Permanent `UseCspReportOnly = true` |
| **SWC003** | `'unsafe-inline'` without nonce |
| **SWC004** | Overly broad CSP sources (`*`, bare `https:`, `unsafe-eval`) |
| **SWC005** | HSTS `max-age` below one year |
| **SWC006** | CSP `object-src` not set to `'none'` |
| **SWC007** | HSTS value omits `includeSubDomains` |
| **SWC008** | `Cross-Origin-Opener-Policy` set to `unsafe-none` |
| **SWC009** | `Permissions-Policy` value is empty |
| **SWC010** | COEP `require-corp` while CORP is explicitly disabled |

### Dependencies

- `Microsoft.CodeAnalysis.Analyzers` `5.6.0` (private)
- `Microsoft.CodeAnalysis.CSharp` `5.12.0` (private)
- No runtime dependency on SafeWebCore

### Packaging mechanics

Custom target `AddAnalyzerToPackage` places the analyzer assembly at `analyzers/dotnet/cs/`. `SuppressDependenciesWhenPacking` and `IncludeBuildOutput=false` follow standard analyzer packaging.

### Package readiness notes

- Correctly marked **preview**
- No icon; no release notes property
- Preview is appropriate until rule set and false-positive rate are validated in real apps
- Covered by `tests/SafeWebCore.Analyzers.Tests` (in the solution) — SWC001–SWC010 with positive and negative cases; the Stryker suite scores **90.67 %**

### Documentation

- `src/SafeWebCore.Analyzers/README.md`
- Changelog tooling section under `[1.6.0]`
- Roadmap v1.5 tooling epics

---

## 4. SafeWebCore.Testing

| Attribute | Value |
|-----------|--------|
| **Path** | `src/SafeWebCore.Testing/` |
| **PackageId** | `SafeWebCore.Testing` |
| **Version (csproj)** | `1.0.0-preview.8` |
| **TFM** | `net10.0` + `net11.0` |
| **IsPackable** | Yes |
| **Published on nuget.org** | **Yes** (preview) |
| **Package readme** | `src/SafeWebCore.Testing/README.md` |
| **Icon** | None |
| **License** | MIT |
| **Source files** | 3 C# files |

### Purpose

Consumer-facing test helpers for asserting security headers, CSP mode, and nonces in integration tests.

### Surface

| Type | Role |
|------|------|
| `HeaderAssertions` | `AssertHasSecurityHeaders`, `AssertHeaderExists`, `AssertHeaderValue`, `AssertHasNoHeader`, CSP enforce/report-only helpers |
| `CspNonceAssertions` | Nonce presence / consistency |
| `CspDirectiveAssertions` | `AssertCspDirective`, `AssertHasNoCspDirective` (exact directive values) |
| `TestHostBootstrapExtensions` | Quick `WebApplicationFactory` / `TestServer` bootstrap |

### Dependencies

- Project reference: `SafeWebCore`
- `Microsoft.AspNetCore.Mvc.Testing` `10.0.*`
- `xunit.v3.assert` `4.0.3`

### Package readiness notes

- Correctly marked **preview**
- README is minimal but packable
- `Microsoft.AspNetCore.Mvc.Testing` is pinned per target (`10.0.15` / `11.0.0`), `xunit.v3.assert` stays `4.0.3`
- Covered by `tests/SafeWebCore.Testing.Tests` (in the solution); the Stryker suite scores **96.20 %**, and `AssertHeaderExists` now reports content headers instead of throwing
- No package icon / release notes / SourceLink

### Documentation

- `src/SafeWebCore.Testing/README.md`
- Referenced from `docs/README.md` quick reference

---

## 4b. SafeWebCore.RequestBlocking (new, Unreleased)

| Attribute | Value |
|-----------|--------|
| **Path** | `src/SafeWebCore.RequestBlocking/` |
| **TFM** | `net10.0` + `net11.0` |
| **Package** | `SafeWebCore.RequestBlocking` `1.0.0` (new companion package) |
| **Dependencies** | `Microsoft.AspNetCore.App` framework reference only |

### Purpose

Reject attacker traffic before the endpoints run: country allow/deny lists, exact IP addresses, IPv4/IPv6 CIDR
ranges, user-agent tokens, wildcard path patterns, never-block exclusions and an opt-in auto-ban with a
replaceable `IIpBanStore`. The block response follows the client — an optional self-contained HTML page for
browser navigations, the status code (or a plain-text body) for API calls and scripts. Header-based
country/client-IP resolution is trusted only from `TrustedProxyIpRanges`, and the startup validator rejects a
header without them.

### Extensibility points

- `IClientCountryResolver` — plug in your own geo-IP provider
- `IIpBanStore` — share bans across instances (Redis, distributed cache, your WAF)
- `IBlockedRequestSink` — SIEM/mail/webhook delivery for blocked requests
- `SkipRequestBlockingAttribute` — exempt a single endpoint

### Documentation

- `src/SafeWebCore.RequestBlocking/README.md` (packaged README)
- `docs/recipes/block-attackers.md` (incident playbook: edge first, then the app)
- Covered by `tests/SafeWebCore.RequestBlocking.Tests` (160 tests per target framework)

---


## 4c. SafeWebCore.FraudDetection.RequestBlocking (new, Unreleased)

| Attribute | Value |
|-----------|--------|
| **Path** | `src/SafeWebCore.FraudDetection.RequestBlocking/` |
| **TFM** | `net10.0` + `net11.0` |
| **Package** | `SafeWebCore.FraudDetection.RequestBlocking` `1.0.0` (new companion package) |
| **Dependencies** | `SafeWebCore.FraudDetection`, `SafeWebCore.RequestBlocking`, `Microsoft.AspNetCore.App` |

### Purpose

Closes the gap between detection and enforcement: `FraudBanEventSink` observes `FraudEvent` and calls
`IIpBanStore.Ban(...)` when `RecommendedAction.BlockRequest`, a minimum `RiskLevel`, a detected scanner or a
minimum suspicion score fires. Authorized pen-tests and bypassed detections are skipped by default; the address
comes from the event fingerprint when present, otherwise from the current HTTP request.

### Registration

`AddFraudBanBridge()`, `AddFraudBanBridge(o => …)`, `AddFraudBanBridge(configuration)` — section
`SafeWebCore:FraudDetection:RequestBlocking`. The bridge registers the blocking services but never enables
`SafeWebCore.FraudDetection` on its own.

### Documentation

- `src/SafeWebCore.FraudDetection.RequestBlocking/README.md` (packaged README)
- Covered by `tests/SafeWebCore.FraudDetection.RequestBlocking.Tests` (35 tests per target framework)
- End-to-end demo: `examples/RequestBlockingDemo`

---

## 4d. SafeWebCore.RequestBlocking.Redis (new, 1.12.0)

| Attribute | Value |
|-----------|--------|
| **Path** | `src/SafeWebCore.RequestBlocking.Redis/` |
| **TFM** | `net10.0` + `net11.0` |
| **Package** | `SafeWebCore.RequestBlocking.Redis` `1.0.0` (new companion package) |
| **Dependencies** | `SafeWebCore.RequestBlocking`, `StackExchange.Redis` 3.6.0, `Microsoft.AspNetCore.App` |

### Purpose

Implements `IIpBanStore` on Redis so bans and the auto-ban hit counter are shared by every instance and every site in a
cluster: site B rejects an address that site A banned. Two keys per address with a TTL, an atomic `INCR` + `PEXPIRE`
Lua script for the counter, a configurable local decision cache and fail-open behavior for Redis outages.

### Registration

`AddSafeWebCoreRequestBlockingRedisStore()` (existing `IConnectionMultiplexer`), `(redisConfiguration)`, `(configure)`,
`(configuration)` — section `SafeWebCore:RequestBlocking:Redis`. Every overload replaces the previously registered store.

### Documentation

- `src/SafeWebCore.RequestBlocking.Redis/README.md` (packaged README)
- Covered by `tests/SafeWebCore.RequestBlocking.Redis.Tests` (32 tests per target framework)

---

# Test projects (`tests/`)

## 5. SafeWebCore.Tests

| Attribute | Value |
|-----------|--------|
| **Path** | `tests/SafeWebCore.Tests/` |
| **TFM** | `net10.0` + `net11.0` |
| **IsPackable** | `false` |
| **In solution** | Yes |
| **Framework** | xUnit v3 (`xunit.v3` 3.2.2) |
| **Host** | `Microsoft.AspNetCore.TestHost` 10.0.10 |
| **Coverage** | `coverlet.collector` 10.0.1 |
| **Latest audit result** | **103 passed**, 0 failed |

### Test files

| File | Focus |
|------|--------|
| `CspBuilderTests.cs` | Fluent CSP builder |
| `CspNonceTagHelpersTests.cs` | Razor nonce TagHelpers |
| `CspReportMiddlewareTests.cs` | Violation reporting pipeline |
| `DiagnosticsEndpointTests.cs` | Opt-in diagnostics endpoint |
| `NetSecureHeadersMiddlewareTests.cs` | Core middleware behavior |
| `NetSecureHeadersOptionsValidationTests.cs` | Startup validation |
| `NonceServiceTests.cs` | Nonce generation |
| `SafeWebCoreMetricsTests.cs` | `System.Diagnostics.Metrics` |
| `SecurePresetsTests.cs` | Preset outputs |
| `ServiceCollectionExtensionsTests.cs` | DI / config / env helpers |
| `TypedPolicyBuildersTests.cs` | Referrer / Permissions / CO* builders |

### Role in release

Primary quality gate for the core package. Must stay green for any SafeWebCore NuGet publish.

---

## 6. SafeWebCore.FraudDetection.Tests

| Attribute | Value |
|-----------|--------|
| **Path** | `tests/SafeWebCore.FraudDetection.Tests/` |
| **TFM** | `net10.0` + `net11.0` |
| **IsPackable** | `false` |
| **In solution** | **No** (gap) |
| **Framework** | xUnit v3 3.2.2 |
| **Latest audit result** | **12 passed**, 0 failed |

### Test files

| File | Focus |
|------|--------|
| `WesternImpersonationDetectorFocusedTests.cs` | Legacy + risk score paths |
| `FraudMetricsTests.cs` | Fraud meters |
| `WebhookFraudEventSinkTests.cs` | Webhook sink POST behavior |

### Role in release

Quality gate for `SafeWebCore.FraudDetection` first publish. Should be added to the solution and CI.

### Notes

- Test SDK package version (`18.4.0`) differs from core tests (`18.8.1`) — align when convenient
- Coverage collector not referenced (optional improvement)


---

# Example projects (`examples/`)

All examples:

- Target `net10.0` and `net11.0`
- Reference local `src/SafeWebCore` (not NuGet)
- Are **not** packable product artifacts
- Built successfully in Release during audit (0 warnings)

## 7. MinimalApi

| Attribute | Value |
|-----------|--------|
| **Path** | `examples/MinimalApi/` |
| **RootNamespace** | `SafeWebCore.Examples.MinimalApi` |
| **Demonstrates** | Strict A+ one-liner, CSP `with` customization, `GetCspNonce()`, CSP report endpoint, `SkipNetSecureHeaders` for health |

## 8. MvcApp

| Attribute | Value |
|-----------|--------|
| **Path** | `examples/MvcApp/` |
| **RootNamespace** | `SafeWebCore.Examples.MvcApp` |
| **Demonstrates** | MVC preset, typed policy builders, path policies, `[CspNonce]`, TagHelpers, layout nonce patterns |

## 9. ApiService

| Attribute | Value |
|-----------|--------|
| **Path** | `examples/ApiService/` |
| **RootNamespace** | `SafeWebCore.Examples.ApiService` |
| **Demonstrates** | API-oriented security header profile and service-style setup |

### Docs

- `docs/examples.md` — feature matrix and run instructions
- Per-example README files where present

---

# Benchmark project (`benchmarks/`)

## 10. JwtBearerDemo

| Attribute | Value |
|-----------|--------|
| **Path** | `examples/JwtBearerDemo/` |
| **RootNamespace** | `SafeWebCore.Examples.JwtBearerDemo` |
| **TFM** | `net10.0` + `net11.0` |
| **Demonstrates** | The misspelled JWT authority from [dotnet/aspnetcore#67991](https://github.com/dotnet/aspnetcore/issues/67991): `--broken` reproduces the silent 401, the default run shows the `SafeWebCore.JwtBearer` fail-fast guard |
| **Run** | `dotnet run -f net11.0` (or `-f net10.0`); `dotnet run -f net11.0 -- --broken` for the buggy baseline |

## 11. SafeWebCore.Benchmarks

| Attribute | Value |
|-----------|--------|
| **Path** | `benchmarks/SafeWebCore.Benchmarks/` |
| **TFM** | `net10.0` — BenchmarkDotNet `0.15.8` has no `Net11_0` runtime moniker, so the host stays on net10.0 while the library it references ships both targets |
| **OutputType** | `Exe` |
| **IsPackable** | No (tooling) |
| **In solution** | No |
| **Library** | BenchmarkDotNet `0.15.8` |
| **Reference** | `SafeWebCore` |
| **Audit build** | Success, 0 warnings |

### Suites

| File | Measures |
|------|----------|
| `CspBuildBenchmarks.cs` | CSP string construction |
| `CspReportParseBenchmarks.cs` | Report parsing |
| `MiddlewarePipelineBenchmarks.cs` | Full middleware hot path |
| `NonceBenchmarks.cs` | Nonce generation / `TryWriteNonce` |
| `PolicyBuilderBenchmarks.cs` | Typed policy builders |
| `PresetBenchmarks.cs` | Preset application |

### Docs

- `docs/benchmarks.md`

---

# Supporting repository assets (not projects)

| Asset | Role |
|-------|------|
| `README.md` | Product landing page |
| `PACKAGE.md` | NuGet readme for **SafeWebCore** (documents 1.8.0) |
| `CHANGELOG.md` | Keep a Changelog; one dated section per release plus a small `[Unreleased]` block for work in progress |
| `CONTRIBUTING.md` | Contributor workflow + public API rules |
| `LICENSE` | MIT |
| `icon.png` | NuGet icon (core package) |
| `docs/*` | Full documentation set |
| `.github/ISSUE_TEMPLATE/*` | Bug / feature templates |
| `.github/PULL_REQUEST_TEMPLATE/*` | PR template |
| `.github/FUNDING.yml` | Sponsors |
| **No** `.github/workflows/*` | **No CI/CD workflows present** (release gap) |

---

# Dependency graph

```text
SafeWebCore.Tests ──────────────► SafeWebCore
SafeWebCore.Testing ────────────► SafeWebCore
SafeWebCore.Benchmarks ─────────► SafeWebCore
examples/* ─────────────────────► SafeWebCore
SafeWebCore.JwtBearer.Tests ► SafeWebCore.JwtBearer


SafeWebCore.FraudDetection.Tests ► SafeWebCore.FraudDetection

SafeWebCore.Analyzers  (standalone Roslyn package)
SafeWebCore.FraudDetection  (standalone; no dependency on SafeWebCore)
SafeWebCore.JwtBearer  (standalone; depends on Microsoft.AspNetCore.Authentication.JwtBearer)

```

---

# Project maturity matrix

| Project | Maturity | Ship as NuGet? | Recommended version policy |
|---------|----------|----------------|----------------------------|
| SafeWebCore | Production (published) | **Yes** (already) | SemVer stable. Latest: **1.12.0** (published 2026-12-28: the Redis ban store and the request-blocking suite; 1.10.0 was the Permissions-Policy/HSTS feature release) |
| SafeWebCore.FraudDetection | Production (published) | **Yes** (already) | Independent identity. Latest: **1.2.0** (prepared 2026-11-15; 1.1.1 was the previous release) |
| SafeWebCore.JwtBearer | Production (published) | **Yes** (already) | Independent identity. Latest: **1.1.2** (packaged README correction — the nuget.org page now states .NET 10 and .NET 11; 1.1.1 was the dependency-maintenance patch, 1.1.0 the multi-targeting release) |
| SafeWebCore.Analyzers | Preview tooling (published) | **Yes (preview only)** | Keep `*-preview.N` until the rules are proven. Latest: **1.0.0-preview.7** (prepared in the working tree — SWC007–SWC010 plus the analyzer test and mutation suites) |
| SafeWebCore.Testing | Preview tooling (published) | **Yes (preview only)** | Keep `*-preview.N`; pin deps before stable. Latest: **1.0.0-preview.8** (prepared in the working tree — `AssertHeaderValue`, `AssertHasNoHeader`, `AssertCspDirective` and the content-header fix) |
| *.Tests | Internal | No | — |
| examples/* | Samples | No | — |
| Benchmarks | Internal tooling | No | — |

---

# Related docs

- [NuGet packages & candidates](nuget-packages.md)
- [Release readiness checklist](release-readiness.md)
- [Roadmap](roadmap.md)
- [Backward compatibility policy](development/backward-compatibility-policy.md)
- [Examples guide](examples.md)
- [Benchmarks](benchmarks.md)
