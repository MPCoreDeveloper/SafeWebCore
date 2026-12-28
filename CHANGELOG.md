# Changelog

All notable changes to SafeWebCore will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

## [1.12.0] — 2026-12-28

### Added
- **`SafeWebCore.RequestBlocking.Redis` 1.0.0 — one ban list for the whole cluster.** New companion package that implements `IIpBanStore` on Redis, so bans and the auto-ban hit counter are shared by every instance **and every site**: when site A blocks or auto-bans an address, site B reads the same key and rejects the next request instead of detecting the attacker again. Two small keys per address (`{prefix}ban:{ip}`, `{prefix}hits:{ip}`) with a TTL, the counter incremented with `INCR` + `PEXPIRE` in one Lua script, and a configurable local decision cache (`LocalCacheDuration`, two seconds by default) that keeps the per-request path off Redis. `FailOpen` (default `true`) isolates Redis outages — one throttled warning per 30 seconds instead of an exception per request — while `FailOpen = false` lets the failure surface. Registration: `AddSafeWebCoreRequestBlockingRedisStore()` (existing `IConnectionMultiplexer`), `(redisConfiguration)`, `(configure)`, `(configuration)`; every overload replaces whatever store was registered before. Covered by `tests/SafeWebCore.RequestBlocking.Redis.Tests` (32 tests per target framework), including the site-A-bans-site-B scenarios.

## [1.11.0] — 2026-12-28

### Added
- **`SafeWebCore.FraudDetection.RequestBlocking` 1.0.0 — the fraud verdict becomes an actual ban.** New companion package that closes the gap between detection and enforcement: `FraudBanEventSink` reacts to every `FraudEvent` and, when a trigger fires (`RecommendedAction.BlockRequest`, a minimum `RiskLevel`, a detected scanner, or a minimum `SuspicionScore`), calls `IIpBanStore.Ban(...)` on the address the blocking middleware already consults. Authorized penetration tests and bypassed detections are skipped by default, the address comes from the event fingerprint when present and otherwise from the current request (`IHttpContextAccessor`), every ban is logged as a `Warning` (`FraudBan`, EventId 4001) with IP/reason/score/risk/duration, and `FraudBanBridgeOptionsValidator` refuses a bridge whose every trigger is off. Registration: `AddFraudBanBridge()`, `AddFraudBanBridge(o => …)` or `AddFraudBanBridge(configuration)` (section `SafeWebCore:FraudDetection:RequestBlocking`); the bridge pulls in the blocking services but never enables `SafeWebCore.FraudDetection` on its own. Covered by `tests/SafeWebCore.FraudDetection.RequestBlocking.Tests` (35 tests per target framework).
- **`examples/RequestBlockingDemo`** — a runnable minimal API that exercises the whole chain without external services: an A+ header set on allowed responses, country/user-agent/path rules, a browser page next to a status code for API calls, the auto-ban, and a real scanner verdict (`X-ZAP-Initiator` + `OWASP ZAP` user agent) that the bridge turns into an IP ban, with `/demo/unban` excluded from blocking so the demo can always be reset. The demo also proves the wiring in Development (`ValidateOnBuild`), which is how the middleware-registration bug above surfaced. Added to `SafeWebCore.slnx`, the examples table and `examples/README.md`.
- **`SafeWebCore.RequestBlocking` 1.0.0 — new companion package that blocks attacker traffic before your endpoints run.** One-liners cover the cases that matter during an incident: country allow-lists (`AllowOnlyNetherlands()`, `AllowOnlyBenelux()`, `AllowOnlyEuropeanUnion()`, `AllowOnlyCountries(...)`) and deny-lists (`BlockCountries(...)`), exact IP addresses, IPv4/IPv6 CIDR ranges, scanner user-agent fragments, wildcard path patterns (`/wp-admin*`, `*.php`) and a never-block exclude list — plus an opt-in auto-ban (`AutoBanOptions`, replaceable via `IIpBanStore`) that escalates repeat offenders from blocked request to blocked address. Header-based country and client-IP resolution (`CF-IPCountry`, `CF-Connecting-IP`, `X-Forwarded-For`) is only trusted from configured `TrustedProxyIpRanges` and the startup validator refuses a header without them, so rules cannot be bypassed by spoofing. Blocked requests reach `IBlockedRequestSink` implementations (default logging sink, failures isolated and counted), the package emits `safewebcore.blocked_requests_total` / `safewebcore.auto_bans_total` / `safewebcore.blocked_request_sink_failures_total`, and `RequestBlockingOptionsValidator` fails fast with actionable `Fix:` messages. The block response follows the client: with `UseHtmlPageForBrowsers` (or `UseBlockedHtmlPage(title, message, contactUrl)` / `UseBlockedHtmlPageFromFile(path)`) a browser navigation (`Accept: text/html`, `Sec-Fetch-Mode: navigate`) receives a self-contained HTML page — built-in or your own, with HTML-encoded `{reason}`, `{statusCode}`, `{requestId}`, `{ipAddress}`, `{country}` and `{path}` placeholders and `Cache-Control: no-store` — while API calls, scripts and probes keep receiving only the configured status code (or the plain-text `ResponseBody`), so no machine ever parses an apology page. The middleware is deliberately **not** registered as a DI service (its constructor takes the next `RequestDelegate`): such a registration made the host fail under `ValidateOnBuild` in Development, which the new demo caught — a regression test now pins the correct pattern. Additive and opt-in: no existing package, public API, default or configuration path changed. Ships with `tests/SafeWebCore.RequestBlocking.Tests` (160 tests per target framework), a packaged README, the incident playbook `docs/recipes/block-attackers.md` and manual chapter 22.

### Changed
- **`SafeWebCore.JwtBearer` 1.1.2 repackages the corrected README** — the page nuget.org renders now states the multi-target support (`.NET 10 & 11`); the assembly and its dependencies are identical to 1.1.1, so this is a metadata-only patch.

### Fixed
- **`SafeWebCore.JwtBearer` 1.1.3 removes CVE-2026-128145 from its dependency graph (denial of service, CVSS 7.5).** `Microsoft.AspNetCore.Authentication.JwtBearer` moves to **10.0.16** on `net10.0` and **11.0.1** on `net11.0`, so the package no longer resolves `Microsoft.Bcl.Cryptography` 10.0.15 / 11.0.0, which [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) lists as affected (fixed in 10.0.16 / 11.0.1). Restore was failing locally and in CI with `NU1903` because warnings are errors here; the build is green again. No public API or behaviour change — only the dependency baseline moves.

## [1.10.0] — 2026-12-02

### Added
- **`SafeWebCore` 1.10.0 — Permissions-Policy coverage and HTTPS-only HSTS** — `PermissionsFeature` now covers the current Permissions-Policy registry with 16 additive values (`bluetooth`, `browsing-topics`, `clipboard-read`, `clipboard-write`, `compute-pressure`, `gamepad`, `identity-credentials-get`, `keyboard-map`, `local-fonts`, `otp-credentials`, `speaker-selection`, `storage-access`, `window-management`, `attribution-reporting` and the two `private-state-token-*` capabilities), so the typed `PermissionsPolicyBuilder` can express them all instead of falling back to a raw string. The new opt-in `NetSecureHeadersOptions.EmitHstsOnlyOverHttps` (default `false`) suppresses `Strict-Transport-Security` on plain-HTTP requests while keeping the historical always-emit behaviour by default. Both changes are additive: existing enum values, defaults, presets and configuration paths are unchanged, and `PublicAPI.Unshipped.txt` records the new surface.
- **`SafeWebCore.Analyzers` SWC010** — warns when `CoepValue` requires CORP while `EnableCorp` is explicitly disabled (or `CorpValue` cleared): the page then blocks cross-origin subresources that do not send a CORP header. The rule ships with positive/negative tests and an updated `AnalyzerReleases.Unshipped.md`; the analyzer package moves to `1.0.0-preview.7`.
- **`SafeWebCore.Analyzers` unit tests and two new rules (SWC005/SWC006)** — a new `tests/SafeWebCore.Analyzers.Tests` project (xUnit v3 on the Microsoft.Testing.Platform runner, both `net10.0` and `net11.0`) covers SWC001–SWC006 with positive and negative cases, run against an in-memory Roslyn compilation so no production code is involved. Two new advisory rules ship: **SWC005** warns when `HstsValue` sets a `max-age` below one year (31536000 seconds), and **SWC006** warns when CSP `object-src` is set to a permissive value instead of `'none'`.
- **`SafeWebCore.FraudDetection` demo, recipe and score-weight tests** — `examples/FraudDetectionDemo` is a runnable minimal API that wires `AddSafeWebCoreFraudDetection`, builds a `ClientFingerprintData` from request signals, calls `IFraudDetector.Analyze` and reacts through a custom `IFraudEventSink`; `docs/recipes/fraud-detection.md` is the copy/paste guide. New `SuspicionScorerTests` pin every per-signal score weight and the cross-signal inconsistency bonuses, `FraudDetectionOptionsDefaultsTests` pin every documented default, and the `PenTestSignalAnalyzer`, detector, options-validator, metrics, dispatcher, webhook and logging tests cover the scanner scoring, bypass check, notification cooldown, verdicts and threshold boundaries, report mapping, constructors, logging, geo-IP enrichment, metric names/tags, every validation rule and the DI wiring — which lifts the package's mutation score from **20.68 % to 93.00 %** (killed 131 → 596; `SuspicionScorer` survivors 89 → 6, `WesternDetectorOptions` 124 → 0, `PenTestSignalAnalyzer` 45 + 11 no-coverage → 6 + 1, the two detectors' survivors + no-coverage 58 → 3, `FraudDetectionOptionsValidator` 35 → 0, the metrics/dispatcher/webhook/`RiskScore` mutants → 0, and the DI wiring to 0 no-coverage with only registration-shape equivalents left; the remaining survivors are equivalent mutants).

- **`SafeWebCore` (core) test hardening** — exact-value tests pin every `SecurePresets` header and CSP value, every `NetSecureHeadersOptions` default, the exact `CspOptions.Build()` output and every `PermissionsFeature` token/allow-list normalisation, so a changed default fails a test instead of silently weakening the out-of-the-box posture. `NetSecureHeadersOptionsValidator` unit tests, middleware full-header-set/event tests, registration guard tests, direct CSP-report/diagnostics/middleware unit tests and `CspBuilder`/`NonceService` coverage then lift the core package's mutation score from **53.53 % to 89.05 %** (killed 440 → 732).

- **`SafeWebCore.JwtBearer` test hardening** — new `JwtBearerHardeningApplicationTests`, `JwtBearerOptionsDefaultsTests`, `JwtBearerConfigurationValidatorBranchTests`, `JwtBearerLoggingConfigurationPostConfigureTests`, `JwtAuthorityValidationGuardBranchTests`, `LoggingConfigurationManagerEdgeTests` and `JwtBearerServiceCollectionExtensionsTests` pin every hardening rule (signed tokens, the clock-skew clamp, algorithm/issuer/audience wiring, the `typ`/`jti`/`nbf`/`iat` and maximum-lifetime constraints), both options classes' defaults, the validator edges, the metadata-logging decorator and the DI registration, lifting the package's mutation score from **57.43 % to 93.57 %** (killed 142 → 232).

- **`SafeWebCore.Analyzers` mutation suite** — `tests/SafeWebCore.Analyzers.Tests/stryker-config.json` makes the analyzer package the fourth mutation-tested project, and the new `DiagnosticDescriptorsTests` (every id/title/message/category/severity/description/help-link/custom-tag of all six descriptors), the registration-method theory (all twelve `AddNetSecureHeaders*` names) and the pattern-analyzer edge tests (interpolated strings, bare `https:`, HSTS `max-age` parsing variants, whitespace-only `object-src`) lift its score from **48.23 % to 91.49 %** (killed 67 → 127). The descriptor factories are now expression-bodied properties and the registration-name set is instance state, so Stryker can attribute those string mutants (no public API or behavior change).

- **`SafeWebCore.Testing` test settlement and mutation suite** — the new `tests/SafeWebCore.Testing.Tests` project (xUnit v3, both target frameworks) with its own `stryker-config.json` covers `HeaderAssertions`, `CspNonceAssertions` and `TestHostBootstrapExtensions`: the aggregate security-header assert (plus one fact per missing header), the enforce/report-only modes, the nonce assertions — including that a nonce token is not spliced together across separate header values — the full guard set and both bootstrap overloads against a real `TestServer`. The first full run measured **88.61 %**; the multi-value, message and override tests lift it to **96.26 %** (killed 70 → 103).

- **`SafeWebCore.Analyzers` gains two rules (SWC007/SWC008)** — **SWC007** warns when `HstsValue` sets a `max-age` but omits `includeSubDomains` (subdomains stay reachable over plain HTTP and the policy is not preload-eligible); **SWC008** warns when `Cross-Origin-Opener-Policy` is explicitly set to the permissive `unsafe-none`, through the `CoopValue` property or the fluent `CoopUnsafeNone()` builder call. Both ship with positive/negative tests, pinned descriptor properties and an updated `AnalyzerReleases.Unshipped.md`, and the analyzer package moves to `1.0.0-preview.5`.

- **`SafeWebCore.Testing` gains `AssertHeaderValue` and `AssertHasNoHeader`** — additive helpers for asserting that a header carries an exact value (including the found-value list in the failure message) and that a header is absent from both the response and its content headers; both reuse the same content-header-aware lookup as `AssertHeaderExists`, which now also backs the CSP mode helpers. The package moves to `1.0.0-preview.7`.

- **`SafeWebCore.Analyzers` gains SWC009 and `SafeWebCore.Testing` gains `AssertCspDirective`** — **SWC009** warns when `PermissionsPolicyValue` is empty or whitespace, because the middleware still emits the header while denying no browser feature (a header scan sees a policy that does not exist). `SafeWebCore.Testing` adds `AssertCspDirective` / `AssertHasNoCspDirective` for asserting one directive's exact value (including boolean directives such as `upgrade-insecure-requests`), backed by a shared `ResponseHeaderReader` that prefers the enforcing CSP header over the report-only one. Analyzers move to `1.0.0-preview.6`, Testing to `1.0.0-preview.8`.

### Changed
- **SWC002 now also detects the member-access form** (`options.UseCspReportOnly = true`) that the documentation's own example uses, which the previous identifier-only match missed. The object-initializer form continues to be reported exactly once.
- **`SafeWebCore.Analyzers` moves to `1.0.0-preview.4`** (was `1.0.0-preview.3`) — ships the analyzer test suite and SWC005/SWC006, so the analyzer package is no longer blocked on "no unit tests" for a future stable release.

### Companion packages
- `SafeWebCore` **1.10.0** — additive feature release: PermissionsFeature coverage and `EmitHstsOnlyOverHttps`; no existing default or behaviour changed.
- `SafeWebCore.Analyzers` **1.0.0-preview.7** — SWC007 (`HstsValue` without `includeSubDomains`), SWC008 (`unsafe-none` COOP), SWC009 (empty `PermissionsPolicyValue`) and SWC010 (COEP without CORP) on top of the test and mutation suites; no runtime code, so the analyzer is still build-time only.
- `SafeWebCore.Testing` **1.0.0-preview.8** — `AssertHeaderValue`, `AssertHasNoHeader` and `AssertCspDirective` plus the `AssertHeaderExists` content-header fix and the test suite; still preview.

### Fixed
- **`WebhookFraudEventSink` now requires an absolute http(s) URL** — on Unix a rooted path such as `/relative/path` parses as an absolute `file://` URI, so the previous absolute-only check accepted it while the same input was rejected on Windows. The constructor now also requires the `http`/`https` scheme, which makes the validation platform-independent and rules out a webhook to a `file:` endpoint. A `file:///etc/passwd` test and a plain-`http` acceptance test pin both sides.
- **`SafeWebCore.Testing.AssertHeaderExists` threw instead of asserting for content headers** — it used `HttpResponseMessage.Headers.Contains(name)`, which throws `InvalidOperationException` (*"Misused header name"*) for a content-only header such as `Content-Type`, so the documented content-header support was unreachable. It now uses `TryGetValues` on the response and content collections, so a content header is reported as present/absent instead of crashing the consumer's test.

### Build & CI
- **SonarCloud pre-check is clean again** — the `-p:SonarProbe=true` build surfaced thirteen findings in the working tree; all were fixed in code without touching the public surface: the empty `AnalyzerPackageMarker` gained `public const string PackageId` (dropping the accepted `S2094`), five redundant null-forgiving operators were removed (`S8969`), the header-value match loop became `Array.Exists` (`S3267`), the double-`Dispose` test now asserts instead of only acting (`S2699`), two `Assert.Equal(true/false, …)` assertions became `Assert.True/False` (`S2701`) and the two `FraudDetectionDemo` helper types moved into `namespace FraudDetectionDemo` (`S3903`). The probe now reports exactly the seven remaining accepted `Won't fix` findings; [sonarcloud-triage.md](docs/development/sonarcloud-triage.md) records the pass.
- **CI package smoke test** — `.github/workflows/ci.yml` now installs the freshly packed `SafeWebCore` nupkg into a throwaway `dotnet new web` app from a local-only NuGet source and builds it, so a broken package (missing asset, bad dependency) fails CI before it can be pushed.
- **Performance gate** — new `.github/workflows/perf-gate.yml` (`workflow_dispatch` + weekly) runs the middleware benchmarks and compares them against `docs/benchmarks/baseline.json` (2.5× tolerance), uploading the raw results. It is deliberately not part of `ci.yml`, so runner noise never blocks a pull request.
- **Reproducible, preview-free builds** — `global.json` pins `sdk.version` `11.0.100` with `allowPrerelease: false`; `SafeWebCore.Testing` pins `Microsoft.AspNetCore.Mvc.Testing` to `10.0.15` / `11.0.0` (was floating `10.0.*` / `11.0.*`) and moves to `1.0.0-preview.5`; the benchmark host is marked `IsPackable=false`.

## [1.9.1] — 2026-11-30

### Added
- **The manual** — a 22-chapter, 59-page book in `docs/manual/src`, published as
  [`docs/SafeWebCore-Manual-1.9.1.pdf`](docs/SafeWebCore-Manual-1.9.1.pdf): installation, presets, the options model, CSP,
  nonces and Tag Helpers, path policies, endpoint overrides, report-only rollout and reporting, diagnostics, telemetry,
  custom policies and validation, configuration binding, the three companion packages, architecture and compatibility, a
  cookbook, how the manual is built, and an option reference. It is generated by `tools/SafeWebCore.Manual` — a console
  app in the solution that converts the chapters to HTML and prints them with headless Chrome or Edge — so no page is
  typeset by hand. The chapter list is in [`docs/README.md`](docs/README.md) and the pipeline is described in Chapter 20.

### Changed
- **Quality gate made explicit**: SafeWebCore is a security library, so it ships only with **SonarCloud all-A** — `reliability_rating`, `security_rating`, `sqale_rating` and `security_review_rating` at `1.0` with zero open issues. The rule now lives in the constitution (principle VII, v1.2.0), `AGENTS.md`, `CONTRIBUTING.md`, the pull-request checklist and the Copilot instructions, and the gate reads the **overall** ratings rather than only the new-code conditions. See [SonarCloud Triage](docs/development/sonarcloud-triage.md) for the queries and the scope rules.
- Dependency maintenance on the latest stable build and test tooling, with no API, default, preset or behavior change: the three test projects move to `Microsoft.NET.Test.Sdk` 18.12.0 (from 18.10.1), `xunit.v3` 4.0.3 (from 4.0.1), `xunit.runner.visualstudio` 4.0.1 (from 4.0.0) and `Microsoft.AspNetCore.TestHost` 10.0.15 on the `net10.0` leg (from 10.0.12; `net11.0` stays on 11.0.0), and `SafeWebCore.Tests` moves `coverlet.collector` to 10.1.1 (from 10.1.0). The opt-in `SonarProbe` pre-check in `Directory.Build.props` uses `SonarAnalyzer.CSharp` 10.37.0.15768 (from 10.36.0.15337). These are build- and test-only packages, so nothing in a published artifact changes. Verified after the bump: build 0 warnings / 0 errors and `dotnet test` 380 passed (190 per target framework).
- Dependency maintenance on the shipped companion packages, with no API, default, preset or behavior change: `SafeWebCore.JwtBearer` moves `Microsoft.AspNetCore.Authentication.JwtBearer` on `net10.0` from 10.0.12 to **10.0.15** (the ASP.NET Core 10.0.x servicing line; `net11.0` stays 11.0.0), `SafeWebCore.Testing` moves `xunit.v3.assert` from 4.0.1 to **4.0.3**, and `SafeWebCore.Analyzers` is rebuilt against `Microsoft.CodeAnalysis.Analyzers` / `Microsoft.CodeAnalysis.CSharp` **5.12.0** (from 5.9.0; `PrivateAssets=all`, so the nuspec still declares no dependencies). Both moved dependencies are consumer-visible floors, so each package ships a new version rather than changing quietly under a version nuget.org already carries.

### Companion packages
- `SafeWebCore.JwtBearer` **1.1.1** — `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.12 → 10.0.15 on `net10.0`; no code, public API or behavior change.
- `SafeWebCore.Testing` **1.0.0-preview.4** — `xunit.v3.assert` 4.0.1 → 4.0.3; still preview.
- `SafeWebCore.Analyzers` **1.0.0-preview.3** — rebuilt against Roslyn 5.12.0; the same four rules, no functional change.
- `SafeWebCore` **1.9.1** — dependency-maintenance patch: the packaged `PACKAGE.md` and the release notes are updated for this release; no code, public API or behavior change on either target.
- `SafeWebCore.FraudDetection` **1.2.0** — unchanged and already published, so the release tag skips it.

### Compatibility
- ✅ **100% backwards compatible** — no public symbol, `PublicAPI.Shipped.txt` baseline, default, preset or configuration path changes on either target. The only consumer-visible difference is a higher minimum patch level for two dependencies, which NuGet resolves automatically on restore.

## [1.9.0] — 2026-11-15

### Added
- **Multi-targeting `net10.0` and `net11.0`** — `SafeWebCore`, `SafeWebCore.FraudDetection`, `SafeWebCore.JwtBearer` and `SafeWebCore.Testing` now pack a `lib/net10.0` **and** a `lib/net11.0` asset, so a .NET 11 application resolves the .NET 11 build (C# 15 compiler, .NET 11 JIT) instead of the net10.0 one. `SafeWebCore.Analyzers` stays `netstandard2.0`, because Roslyn loads it into the compiler host and that host is not always the .NET 11 runtime.
- Per-target dependencies, so no target inherits a package built for another runtime: `SafeWebCore.JwtBearer` references `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.12 on `net10.0` and 11.0.0 on `net11.0`; `SafeWebCore.Testing` floats `Microsoft.AspNetCore.Mvc.Testing` `10.0.*` on `net10.0` and `11.0.*` on `net11.0`. The net10.0 dependency floors are unchanged.
- Mutation testing with **Stryker.NET 5.1.0**, pinned as a local tool in `.config/dotnet-tools.json`: one `stryker-config.json` per test project (Microsoft.Testing.Platform runner, the `net10.0` build of the multi-targeted sources, `break: 0` so a run never fails a build). The baseline is recorded in [Mutation Testing](docs/development/mutation-testing.md) — `SafeWebCore` 53.53 %, `SafeWebCore.JwtBearer` 57.43 %, `SafeWebCore.FraudDetection` 20.68 % — with what each surviving mutant means. Runs are explicit, never part of `dotnet test` or CI.

### Changed
- Tests, examples and CI cover both targets: `dotnet test` runs 380 test runs (190 per target framework), and CI installs the .NET 11 SDK (builds every target) plus the .NET 10 runtime (runs the net10.0 leg).
- C# 15 collection-expression arguments replace the equivalent constructor calls where the capacity or comparer is known: `[with(capacity: …)]` and `[with(comparer: …)]` in the options validator and the diagnostics preview, which removes the growth reallocations of the headers map and the warnings list. Union types and closed hierarchies are deliberately not adopted — they require .NET 11 runtime attributes (`UnionAttribute`, `IsClosedTypeAttribute`) and would fork the net10.0 build with `#if` for no runtime gain.
- The benchmark host stays on `net10.0`: the pinned BenchmarkDotNet `0.15.8` does not recognise `net11.0` (`GetRuntimeVersion not implemented for NotRecognized`); the suite is documented so the target can be added with the first stable BenchmarkDotNet that supports it.
- Publishing is keyless. `.github/workflows/publish-nuget.yml` replaces `nuget-publish.yml` and `nuget-publish-jwtbearer.yml` and uses nuget.org **trusted publishing**: GitHub issues an OIDC token, nuget.org exchanges it for a one-hour API key, and the push uses that key. The `NUGET_API_KEY` secret — the one that expired — is no longer used or needed; the only remaining configuration is the `NUGET_USER` repository secret, and the nuget.org policy must name `publish-nuget.yml`. A manual `workflow_dispatch` can publish without a tag through the `publish` input, the JwtBearer package now publishes with the release instead of on every `master` push, and a `concurrency` group keeps two publishes from racing.
- Sonar-driven cleanup with no behavior change: `LoggingConfigurationManager` now guards its rate-limit state with `System.Threading.Lock` instead of `object` (the compiler emits `EnterScope`/`ExitScope`, cheaper than `Monitor`), two JwtBearer start-up tests assert the absence of an exception instead of only awaiting, and an unused local in the metrics test is gone. `Directory.Build.props` also gained an opt-in `SonarProbe` property that references `SonarAnalyzer.CSharp` 10.36.0.15337 for a local pre-check (`-p:SonarProbe=true`), so the next analysis arrives without findings the dashboard has not seen; it is off by default and changes nothing in a normal build.
- Flaky-test fix, no product change: `FraudMetricsTests` listened to the metrics by meter *name*, so a dispatcher test incrementing its own `SafeWebCoreFraudMetrics` instance in parallel made `FraudAnalysesCounterIncrements` fail intermittently (`Expected: 2, Actual: 3` — roughly one full-suite run in four). The listener now enables the exact instrument instance; 10 consecutive fraud-suite runs and 5 consecutive full-suite runs are green.

### Companion packages
- `SafeWebCore.FraudDetection` **1.2.0** — multi-targets `net10.0` and `net11.0`; no code, public API or behavior change.
- `SafeWebCore.JwtBearer` **1.1.0** — multi-targets `net10.0` and `net11.0`, with `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.12 on `net10.0` (unchanged floor) and 11.0.0 on `net11.0`; the metadata rate-limit guard moves from `object` to `System.Threading.Lock`.
- `SafeWebCore.Testing` **1.0.0-preview.3** — multi-targets `net10.0` and `net11.0`, with `Microsoft.AspNetCore.Mvc.Testing` `10.0.*` / `11.0.*` per target. Stays preview.
- `SafeWebCore.Analyzers` **1.0.0-preview.2** — unchanged, no source change; the tag push skips it because nuget.org already carries that version.

### Compatibility
- ✅ **100% backwards compatible** — the public API surface, `PublicAPI.Shipped.txt` baselines, defaults, presets and configuration paths are unchanged on both targets. The net10.0 asset behaves exactly like 1.8.1, and `SafeWebCore.Analyzers` (still `netstandard2.0`, still `1.0.0-preview.2`) is untouched.

---

## [1.8.1] — 2026-09-29

### Added
- [SonarCloud Triage](docs/development/sonarcloud-triage.md) — how the analysis is scoped, how a new finding is triaged, and the ten findings that are deliberately accepted: eight `Won't fix` (six `[Obsolete]` members kept for backward compatibility, the instance method that cannot become `static` without breaking callers, and the analyzer package marker) and two `False positive` (`[LoggerMessage]`-generated code that the analyser cannot see). Indexed from `docs/README.md` and pointed at from the release-readiness checklist.

### Changed
- Dependency maintenance on the latest **stable** releases, with no API, default, preset or behavior change: `SafeWebCore.JwtBearer` moves to `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.12; the test projects to `Microsoft.NET.Test.Sdk` 18.10.1, `xunit.v3` 4.0.1, `Microsoft.AspNetCore.TestHost` 10.0.12 and `coverlet.collector` 10.1.0; and `SafeWebCore.Testing` to `xunit.v3.assert` 4.0.1. `Microsoft.CodeAnalysis.PublicApiAnalyzers` (5.6.0), `Microsoft.CodeAnalysis.Analyzers` / `Microsoft.CodeAnalysis.CSharp` (5.9.0), `xunit.runner.visualstudio` (4.0.0) and `BenchmarkDotNet` (0.15.8) were already on their latest stable release; `Microsoft.AspNetCore.Mvc.Testing` stays floating on `10.0.*` and resolves to 10.0.12.
- Internal deduplication of the fraud detectors and the security-header pipeline — the pen-test signal scoring, the authorization-check notification flow and the path-policy resolution existed as byte-identical copies in `GeoCulturalConsistencyDetector` / `WesternImpersonationDetector` and in `NetSecureHeadersMiddleware` / `NetSecureHeadersDiagnosticsService`. They now live once, in the internal `PenTestSignalAnalyzer` and `PathPolicyResolver` helpers that both call sites use, so a score, a throttle rule or a policy-resolution rule can only change in one place. No public API, default, preset, configuration path or behavior change.
- Internal code-quality cleanup with no behavior change: the repeated CSP source literals in `SecurePresets`, `CspOptions` and `CrossOriginPolicyBuilder` now name one private constant per file, and the path-policy lookup walks the list by index instead of allocating an enumerator per request. Every emitted header value, directive and policy-resolution outcome is identical.

### Companion packages
- `SafeWebCore.FraudDetection` **1.1.1** — the same internal cleanup; no public API, default or behavior change.
- `SafeWebCore.JwtBearer` **1.0.1** — `Microsoft.AspNetCore.Authentication.JwtBearer` dependency updated from 10.0.11 to 10.0.12 (the package now requires that patch or newer). Packaging parity with core and FraudDetection finally lands here too: a `.snupkg` symbol package with SourceLink and deterministic builds, release notes in the nuspec, and the badge-corrected packaged `README.md` that `--skip-duplicate` kept skipping at 1.0.0.
- `SafeWebCore.Analyzers` and `SafeWebCore.Testing` **1.0.0-preview.2** — the SonarCloud cleanup, plus `xunit.v3.assert` 4.0.1 in Testing. Both stay preview.

### Compatibility
- ✅ **100% backwards compatible** — internal refactors, dependency maintenance and documentation only. No public API, default, preset, configuration path or behavior change, so a 1.8.0 configuration keeps behaving exactly as before.
- The public API baselines are unchanged: all three `PublicAPI.Unshipped.txt` files still hold only `#nullable enable`, so no symbol moved from unshipped to shipped in this release.

---

## [1.8.0] — 2026-09-27

### Added
- `SafeWebCoreMetrics.SecurityEventSinkFailures` (`safewebcore.security_event_sink_failures_total`) and `SafeWebCoreFraudMetrics.FraudEventSinkFailures` (`safewebcore.fraud_event_sink_failures_total`) — a sink failure that a dispatcher isolates is now counted instead of disappearing.
- `SecurityEventDispatcher(IEnumerable<ISecurityEventSink>, SafeWebCoreMetrics?)` — overload for the failure counter. The existing single-argument constructor keeps working.
- `RiskLevel.Unclassified` (`= 4`, appended last) — the level for a verdict the library does not recognize, so an unknown verdict is never reported as `Low`.
- `SafeWebCore.FraudDetection` moves to the three-part version `1.1.0` (was the four-part `1.0.0.0`, which NuGet normalizes to the already-published `1.0.0`) and reaches packaging parity with core: `icon.png` inside the package, a `.snupkg` symbol package with SourceLink, and `PackageReleaseNotes` in the nuspec metadata.

### Companion package: `SafeWebCore.JwtBearer` 1.0.0 (published 2026-09-10)
- **New companion module: `SafeWebCore.JwtBearer`** — makes a misconfigured JWT authority fail loud (or fail fast) at startup instead of silently returning `401` for everything. Solves dotnet/aspnetcore#67991 (reported by Stephan van Rooij) today, while the .NET team schedules the fix for .NET 12 Planning. Implements `AddJwtBearerAuthorityValidation`, `AddJwtBearerHardening`, and the one-liner `AddSafeWebCoreJwtBearer`.
- `SafeWebCore.JwtBearer` token hardening — optional: require signed tokens / reject `alg: none`, algorithm allow-list, `typ` header checks (`JWT`/`at+jwt`), audience/issuer enforcement, maximum clock skew and token lifetime, `jti`/`nbf`/`iat` requirements.
- `SafeWebCore.JwtBearer` runtime metadata logging — wraps the OpenID Connect configuration manager so metadata retrieval failures are logged at Error (4xx) / Warning level during runtime, not only at startup.
- `SafeWebCore.JwtBearer` empty-JWKS detection — a discovery document that loads but contains **no signing keys** is now a permanent configuration error: `Error` log + startup throw when `FailFast`, down-gradable to a `Warning` via `RequireSigningKeys = false`.
- `SafeWebCore.JwtBearer` optional `PeriodicValidationInterval` — background re-validation of the authority while the app runs (never throws; permanent → Error, transient → Warning). Closes the last-known-good observability gap for identity-provider outages after a healthy start.
- `examples/JwtBearerDemo` — runnable reproduction of issue #67991 (broken vs. fixed behavior) and `StephanReproIntegrationTests` proving both sides.
- Note: this module reached nuget.org on **2026-09-10** as `SafeWebCore.JwtBearer` `1.0.0`, from the same workspace commits recorded here; the repository has no tag for that publish, so its changes appear in a CHANGELOG section for the first time. The `v1.8.0` release train carries `SafeWebCore.JwtBearer` `1.0.0` unchanged, so NuGet skips it as a duplicate.

### Security
- `SecurityEventDispatcher` isolates a throwing `ISecurityEventSink` per sink instead of letting it end delivery for every sink registered after it. All three call sites discard the returned task, so a bare loop lost the remaining events and surfaced the failure only as an unobserved task exception; a failing sink can no longer mute the others.
- Verdict mappings now fail closed: `RiskScore.FromScoreAndVerdict` maps an unrecognized verdict to `RiskLevel.Unclassified` (never `Low`) and the shared verdict-to-action mapping maps it to `RecommendedAction.BlockRequest` (never `NoAction`). An unrecognized verdict is therefore never reported as *safe*.
- `AdditionalHeaders` may no longer name a header the library owns (HSTS, X-Frame-Options, CSP, NEL, Reporting-Endpoints, and the rest of the typed set). Startup validation fails with the options scope and a `Fix:` that points at `CustomPolicies` / `IHeaderPolicy`, because assigning the response header indexer replaced the library value — for CSP including the per-request `{nonce}` substitution, which silently dropped the nonce authorization of every script and style the app emits.

### Compatibility
- ✅ **100% backwards compatible** — the new counters, the `SecurityEventDispatcher` overload and `RiskLevel.Unclassified` are additive, and existing registrations plus `PathPolicies.Add(new PathPolicyOptions { ... })` replacement semantics behave exactly as in 1.7.0.
- ⚠️ **Intentional tightening** — a configuration that named a library-owned header in `AdditionalHeaders` now fails at startup instead of silently replacing the library value. Move the entry to `CustomPolicies` (`IHeaderPolicy`) when the replacement is deliberate.
- ⚠️ A consumer `switch` over `RiskLevel` without a default arm needs one new arm for `Unclassified`; every other enum member keeps its value.

---

## [1.7.0] — 2026-08-04

### Added
- `SecurePresets.OwaspApi()` and `AddNetSecureHeadersOwaspApiPreset(...)` — preset aligned with the **OWASP API Security Top 10** recommended response-header hardening for API endpoints (HSTS, nosniff, no-referrer, no cross-domain policies, server/X-Powered-By removal, browser-document headers disabled).
- `SecurePresets.OwaspApiPath(...)` — path policy helper for OWASP API-aligned headers on specific prefixes (default `/api`).
- `SecurePresets.NSwag()` and `AddNetSecureHeadersNSwagPreset(...)` — preset for the **NSwag UI** (Rico Sutter's NSwag / NSwagStudio). NSwag is stricter than classic Swagger UI: assets load from `https://unpkg.com/nswag/` and CSP uses nonces + `'strict-dynamic'` with **no `'unsafe-inline'`**.

### Security
- Resolved issue #3: `NetSecureHeadersOptions.PathPolicy(...)` now inherits all unspecified settings from the global configuration instead of falling back to library defaults — preventing accidental security header downgrades (e.g. a weaker HSTS on `/api`).
- `ApplyPreset(...)` and `Clone()` are now public — the official inheritance mechanism for building path policies and custom presets from an existing options instance.

### Compatibility
- ✅ **100% backwards compatible** — all new presets, path-policy inheritance APIs, and registration helpers are additive and opt-in. Existing `PathPolicies.Add(new PathPolicyOptions { ... })` replacement semantics are unchanged.

---

## [1.6.0] — 2026-07-25

### Added
- `AddNetSecureHeadersFromConfiguration(IConfiguration, string sectionName = "NetSecureHeaders")` and `AddNetSecureHeadersFromConfiguration(IConfigurationSection)` for direct configuration binding into `NetSecureHeadersOptions`.
- `AddNetSecureHeadersForEnvironment(...)` and `AddNetSecureHeadersStrictAPlusForEnvironment(...)` as opt-in rollout helpers that default CSP to report-only mode outside production unless the caller overrides it.
- `MapSafeWebCoreDiagnostics(...)` as an opt-in endpoint for previewing effective headers, matched path policies, and CSP mode.
- Internal diagnostics service infrastructure to compute effective SafeWebCore policy output without changing runtime behavior.
- `SafeWebCore.Analyzers` package (initial preview) to start the `v1.5` tooling roadmap.

### Observability (v1.6)
- Added opt-in metrics using `System.Diagnostics.Metrics` (meter names: `SafeWebCore` and `SafeWebCore.FraudDetection`).
  - Core counters: `headers_applied_total`, `csp_violations_total`, `path_policy_matches_total`.
  - Fraud counters: `fraud_analyses_total`, `fraud_events_by_risk_total` (tagged `risk_level`), `fraud_events_by_verdict_total` (tagged `verdict`).
  - Metrics are registered automatically but only produce data when observed (OpenTelemetry, Prometheus, etc.).
- `FraudEvent.Report` now includes the additive `Risk` (`RiskScore` + `RiskLevel`) property.
- `LoggingFraudEventSink` now includes `RiskLevel` in the default log message.
- Existing `ISecurityEventSink` / `SecurityEventDispatcher` and `IFraudEventSink` / `FraudEventDispatcher` remain the primary event extensibility points.
- Tests added using `MeterListener` (unit + integration through real middleware).

### Fraud action pipeline (v1.6 Epic 9.2)
- Added additive `IFraudEventSink` + `FraudEvent` for reacting to fraud analysis results (logging, metrics, webhooks, custom actions).
  - Register sinks with `AddFraudEventSink<T>()`.
  - A default `LoggingFraudEventSink` is registered automatically (emits at Information level when enabled).
  - Both `GeoCulturalConsistencyDetector` and the legacy `WesternImpersonationDetector` dispatch events after producing a `FraudReport`.
  - `FraudReport` and `Analyze(...)` contract are unchanged — this is purely additive.
  - This delivers the first concrete part of Epic 9.2 (fraud action pipeline abstractions).

### Tooling (v1.5)
- Added `SafeWebCore.Analyzers` package (initial preview) for build-time diagnostics.
  - **SWC001**: Registration without `UseNetSecureHeaders()`
  - **SWC002**: Permanent `UseCspReportOnly = true`
  - **SWC003**: `'unsafe-inline'` without nonce
  - **SWC004**: Overly broad CSP sources (`*`, bare `https:`, `unsafe-eval`)
- Added `SafeWebCore.Testing` package (preview) with:
  - Header assertions (`AssertHasSecurityHeaders`, `AssertHasCspEnforceMode`, etc.)
  - CSP and nonce assertions
  - Test host / bootstrap helpers for quick integration test setup
- Added practical recipe documentation under `docs/recipes/` (MVC+CDN, Swagger, Blazor, Report-Only rollout, Reverse Proxy/IIS).

### Changed
- Startup validation messages now include concrete remediation guidance for CSP report-only misuse, normalized path-prefix collisions, duplicate additional headers, and invalid reporting endpoint URLs.

### Tests
- Added coverage for configuration binding, environment-aware registration helpers, improved validation messages, and diagnostics endpoint behavior.

### Documentation
- Expanded `docs/getting-started.md` with configuration-based setup and environment-aware rollout guidance.
- Expanded `docs/advanced-configuration.md` with diagnostics endpoint usage, actionable validation examples, and updated troubleshooting guidance.
- Updated `README.md`, `PACKAGE.md`, and `docs/README.md` to surface the completed `v1.4` feature set clearly.

### Compatibility
- ✅ **100% backwards compatible** — all new registration helpers, diagnostics features, and validation improvements are additive and opt-in.

---

## [1.3.5] — 2026-05-09

### Added
- `RemoveXPoweredBy` option (defaults to `false`; enabled automatically by all Strict A+ presets) to remove the `X-Powered-By` response header.
- First-class support for the `NEL` (Network Error Logging) header via new options `EnableNel` and `NelValue`.
- `ReportingEndpoints` integration example for NEL in documentation.

### Changed
- `Server` and `X-Powered-By` header removal now consistently use `HttpResponse.OnStarting` for the highest possible reliability against headers added late in the pipeline (Kestrel, hosting layer, other middleware).
- Strict A+ (and derived presets: Api, Mvc, Blazor, SpaReverseProxy) no longer emit four Permissions-Policy directives that securityheaders.com and Chromium-based browsers flag as invalid:
  - `identity-credentials-get`
  - `otp-credentials`
  - `publickey-credentials-create`
  - `window-management`
- Permissions-Policy in StrictAPlus now only contains scanner-safe, currently recognised Chromium feature tokens while keeping a strong deny-all posture.

### Documentation
- Major expansion of "Server Header Removal" and new dedicated "X-Powered-By Header Removal" sections in `docs/security-headers.md`.
- Clear explanation of `OnStarting` behaviour and real-world hosting limitations (IIS AspNetCoreModule, reverse proxies, CDNs).
- Added concrete `web.config` example for complete IIS removal.
- Updated all version references, quick-start examples, and "What's New" sections across README.md, PACKAGE.md, docs/getting-started.md, and docs/presets.md.
- New feature highlights added to PackageReleaseNotes in the .csproj.

### Fixed
- **`WebhookFraudEventSink` now requires an absolute http(s) URL** — on Unix a rooted path such as `/relative/path` parses as an absolute `file://` URI, so the previous absolute-only check accepted it while the same input was rejected on Windows. The constructor now also requires the `http`/`https` scheme, which makes the validation platform-independent and rules out a webhook to a `file:` endpoint. A `file:///etc/passwd` test and a plain-`http` acceptance test pin both sides.
- Eliminated "invalid directive" warnings reported by securityheaders.com for Permissions-Policy when using Strict A+ presets.
- Ensured `X-Powered-By` is removed by default when using `AddNetSecureHeadersStrictAPlus()` and related preset helpers.

**No breaking changes** — fully backward compatible. All new options default to previous behaviour.

---

## [1.3.0] — 2026-05-02

### Changed

- **`StrictAPlus` preset — Permissions-Policy browser-compatibility cleanup**

  The `StrictAPlus` (and all presets derived from it: `Api`, `Mvc`, `Blazor`, `SpaReverseProxy`) no longer emits Permissions-Policy tokens that are absent from the current spec. Chromium-based browsers log each unrecognised token as a console warning, which surfaced as noise for consumers of the preset.

  **Removed (8 stale tokens — no longer in the Permissions Policy spec):**

  | Token | Reason |
  |---|---|
  | `ambient-light-sensor` | Removed from spec; not recognised by Chromium |
  | `battery` | Was in old Feature Policy; never added to Permissions Policy |
  | `cross-origin-isolated` | Document Policy concept, not a Permissions Policy feature |
  | `document-domain` | Proposed but removed before standardisation |
  | `execution-while-not-rendered` | Removed from spec |
  | `execution-while-out-of-viewport` | Removed from spec |
  | `navigation-override` | Removed from spec |
  | `sync-xhr` | Deprecated and removed from spec |

  **Added (7 modern tokens — standardised 2022–2024):**

  | Token | Standardised since |
  |---|---|
  | `clipboard-read` | Chrome 76 / Permissions Policy v2 |
  | `clipboard-write` | Chrome 76 / Permissions Policy v2 |
  | `identity-credentials-get` | Chrome 116 (FedCM) |
  | `local-fonts` | Chrome 103 |
  | `otp-credentials` | Chrome 93 (WebOTP) |
  | `publickey-credentials-create` | Chrome 108 (WebAuthn L2) |
  | `window-management` | Chrome 100 (replaces `window-placement`) |

  The preset now emits **28 recognised feature tokens** — all denied — providing full coverage without browser console noise.

### Tests

- Added `StrictAPlusPermissionsPolicyIncludesModernTokens` — asserts all 7 new tokens are present.
- Added `StrictAPlusPermissionsPolicyExcludesStaleTokens` — asserts all 8 removed tokens are absent, preventing regressions.

### Compatibility

- ✅ **100% backwards compatible** with v1.0.0 – v1.2.0
- The `PermissionsPolicyValue` string changes, but it is still a valid Permissions-Policy header value. Any application that overrides `PermissionsPolicyValue` manually (as the stopgap pattern) is unaffected.



## [1.1.0] — 2025-06-28

### Added

- **`HttpContext.GetCspNonce()` extension method** — Discoverable way to retrieve the per-request CSP nonce without magic strings. Available via `using SafeWebCore.Extensions;`.
  ```csharp
  var nonce = HttpContext.GetCspNonce();
  ```
- **`NonceService.TryWriteNonce(Span<char>, out int)`** — Zero-allocation overload that writes the nonce directly into a caller-provided buffer. Ideal for high-throughput scenarios or writing directly into response buffers.
  ```csharp
  Span<char> buffer = stackalloc char[NonceService.NonceLength];
  if (nonceService.TryWriteNonce(buffer, out int written))
  {
      // Use buffer[..written] — no heap allocation
  }
  ```
- **`NonceService.NonceLength` constant** — Public constant (44) for the length of a generated nonce string. Eliminates magic numbers when pre-allocating buffers.

### Changed

- **CSP template is now pre-built once** in the middleware constructor instead of being rebuilt on every request. Only the lightweight `string.Replace("{nonce}", nonce)` runs per-request. This significantly reduces per-request allocations.
- **`CspOptions.Build()` uses `StringBuilder`** — Replaced `List<string>` + interpolated string allocations + `string.Join` with a pre-sized `StringBuilder(512)`. Eliminates ~20 intermediate string allocations per call.
- **`CspReportMiddleware` now passes `CancellationToken`** — `ReadToEndAsync` uses `context.RequestAborted` for proper cancellation when clients disconnect.
- **`CspNonceAttribute` uses C# pattern matching** — Collapsed nested conditionals into a single `is string { Length: > 0 } nonce` pattern expression.
- **Preset application extracted to `ApplyPreset` helper** — Internal `NetSecureHeadersOptions.ApplyPreset()` method consolidates the 20+ line property copy into a single reusable call. Adding new options in the future requires updating only one place.

### Compatibility

- ✅ **100% backwards compatible** with v1.0.0
- All existing public APIs (`AddNetSecureHeadersStrictAPlus`, `UseNetSecureHeaders`, `CspBuilder`, `[CspNonce]`, CSP reporting) remain unchanged
- No breaking changes to method signatures, behavior, or configuration
- All 40 existing tests pass without modification

---

## [1.0.0] — 2025-06-15

### Added

- Strict A+ preset — `AddNetSecureHeadersStrictAPlus()` for one-line A+ configuration on securityheaders.com
- Fluent `CspBuilder` with full CSP Level 3 (W3C Recommendation) directive coverage
- CSP Level 4 support — Trusted Types (`require-trusted-types-for`, `trusted-types`), `fenced-frame-src`
- Per-request cryptographic nonce generation with `stackalloc` + `RandomNumberGenerator` (zero heap allocations)
- `[CspNonce]` action filter attribute for Razor view nonce injection
- Built-in CSP violation reporting middleware (`/csp-report` endpoint)
- Extensible `IHeaderPolicy` interface for custom header policies
- Full security header suite: HSTS, X-Frame-Options, X-Content-Type-Options, Referrer-Policy, Permissions-Policy, COEP, COOP, CORP, X-DNS-Prefetch-Control, X-Permitted-Cross-Domain-Policies
- Server header removal
- Comprehensive documentation and test suite

[Unreleased]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.12.0...HEAD
[1.12.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.11.0...v1.12.0
[1.11.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.10.0...v1.11.0
[1.10.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.9.0...v1.10.0
[1.8.1]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.8.0...v1.8.1
[1.8.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.7.0...v1.8.0
[1.7.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.6.0...v1.7.0
[1.6.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.3.5...v1.6.0
[1.3.5]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.3.0...v1.3.5
[1.3.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/MPCoreDeveloper/SafeWebCore/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/MPCoreDeveloper/SafeWebCore/releases/tag/v1.0.0
