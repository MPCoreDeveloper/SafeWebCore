# SafeWebCore.Analyzers

`SafeWebCore.Analyzers` is the tooling package for SafeWebCore (`v1.5` and newer).

**Current version:** 1.0.0-preview.6

## Purpose

This package provides Roslyn analyzers that catch common SafeWebCore integration mistakes at build time, before they become runtime or production issues.

## Rules

### SWC001 — SafeWebCore middleware is registered but not used

**Severity:** Warning  
**Category:** SafeWebCore

**When reported:**  
You call one of the registration methods:

- `AddNetSecureHeaders(...)`
- `AddNetSecureHeadersStrictAPlus(...)`
- `AddNetSecureHeadersFromConfiguration(...)`
- `AddNetSecureHeaders*Preset(...)`
- `AddNetSecureHeadersForEnvironment(...)`
- `AddNetSecureHeadersStrictAPlusForEnvironment(...)`

...but `UseNetSecureHeaders()` is never called on the application pipeline.

**Why it matters:**  
Registration only adds services. Without `UseNetSecureHeaders()`, the middleware never runs and no security headers are emitted.

**Example of the problem:**

```csharp
// In Program.cs or Startup
builder.Services.AddNetSecureHeadersStrictAPlus();

// ... later in the pipeline
app.UseRouting();
// Missing: app.UseNetSecureHeaders();
app.MapControllers();
```

**Fix:**

```csharp
app.UseNetSecureHeaders();   // Add this
```

The analyzer uses a compilation-wide heuristic. It reports on every registration call when no `UseNetSecureHeaders` call is found anywhere in the compilation.

### SWC002 — CSP is configured in report-only mode

**Severity:** Warning  
**Category:** SafeWebCore

**When reported:**  
`UseCspReportOnly = true` is set (either directly or in object initializers / configuration).

**Why it matters:**  
Report-only mode is very useful during development and rollout, but it is frequently left permanently enabled. This means CSP violations are only logged — the policy never actually blocks anything.

**Example of the problem:**

```csharp
builder.Services.AddNetSecureHeadersStrictAPlus(opts =>
{
    opts.UseCspReportOnly = true;   // ← Warning SWC002
});
```

**Recommended practice:**
- Use report-only during development/staging (via `AddNetSecureHeaders*ForEnvironment` helpers)
- Explicitly set `UseCspReportOnly = false` when you are ready to enforce
- Or remove the flag entirely when you want strict enforcement

### SWC005 — HSTS max-age is shorter than one year

**Severity:** Warning

**When reported:** `HstsValue` is assigned a value whose `max-age` is below **31536000 seconds** (one year), for example `opts.HstsValue = "max-age=3600"`.

**Why it matters:** HSTS preload requires a `max-age` of at least one year. A shorter value weakens protection against protocol-downgrade and cookie-hijacking attacks.

**Fix:** Use at least `max-age=31536000` (the Strict A+ preset uses `63072000`).

### SWC006 — CSP object-src is not set to 'none'

**Severity:** Warning

**When reported:** `object-src` is set to a permissive value such as `'self'` or `https:`, via the `ObjectSrc` options property (`opts.Csp = opts.Csp with { ObjectSrc = "'self'" }`) or the `.ObjectSrc(...)` builder call.

**Why it matters:** `object-src` controls `<object>`, `<embed>` and `<applet>`. Unless you embed legacy plugin content, `'none'` is recommended; Google CSP Evaluator flags a permissive `object-src`.

**Fix:** Set `object-src` to `'none'` (this is already the default in `CspOptions` and every preset).

### SWC007 — HSTS does not include subdomains

**Severity:** Warning

**When reported:** `HstsValue` sets a `max-age` but omits the `includeSubDomains` directive, for example `opts.HstsValue = "max-age=31536000"` or `opts.HstsValue = "max-age=63072000; preload"`.

**Why it matters:** Without `includeSubDomains` the HSTS policy only covers the exact host, so every subdomain stays reachable over plain HTTP. The HSTS preload list also requires `includeSubDomains` together with a one-year `max-age`.

**Fix:** Add `includeSubDomains` (the Strict A+ preset already uses `max-age=63072000; includeSubDomains; preload`).

### SWC008 — Cross-Origin-Opener-Policy is set to 'unsafe-none'

**Severity:** Warning

**When reported:** `Cross-Origin-Opener-Policy` is explicitly set to the permissive `unsafe-none`, via the `CoopValue` options property (`opts.CoopValue = "unsafe-none"`) or the fluent `CoopUnsafeNone()` builder call.

**Why it matters:** `unsafe-none` is the browser default: it lets a cross-origin opener keep a window reference, which is what cross-origin isolation (and `Cross-Origin-Embedder-Policy: require-corp`) is designed to prevent. Explicitly opting into it silently gives up that protection — for example when a CI style check is "made green" by pinning the header.

**Fix:** Use `same-origin` (the default in `CrossOriginPolicyBuilder`), or `same-origin-allow-popups` for a deliberate popup-based sign-in flow.

### SWC009 — Permissions-Policy value is empty

**Severity:** Warning

**When reported:** `PermissionsPolicyValue` is assigned an empty or whitespace string, for example `opts.PermissionsPolicyValue = ""` or `opts.PermissionsPolicyValue = "   "`.

**Why it matters:** The middleware still emits a `Permissions-Policy` header, but an empty value denies no browser feature. A header scan then sees the header and grades it as present while every powerful feature (camera, microphone, geolocation) stays available to every origin.

**Fix:** Configure at least one directive, for example `PermissionsPolicyValue = "camera=(), microphone=(), geolocation=()"` (the presets already ship a baseline), or set `EnablePermissionsPolicy = false` when you deliberately do not want the header.

## Current status

- **SWC001** — Detects registration without `UseNetSecureHeaders()`
- **SWC002** — Detects permanent `UseCspReportOnly = true` (identifier and member-access forms)
- **SWC003** — Detects `'unsafe-inline'` without a nonce
- **SWC004** — Detects overly broad CSP sources (`*`, bare `https:`, `unsafe-eval`)
- **SWC005** — Detects an HSTS `max-age` below one year (31536000 seconds)
- **SWC006** — Detects a CSP `object-src` that is not set to `'none'`
- **SWC007** — Detects an HSTS `HstsValue` that sets a `max-age` without `includeSubDomains`
- **SWC008** — Detects an explicit `Cross-Origin-Opener-Policy: unsafe-none`
- **SWC009** — Detects an empty or whitespace `PermissionsPolicyValue`

Every rule has positive and negative unit tests in `tests/SafeWebCore.Analyzers.Tests` (xUnit v3 on the Microsoft.Testing.Platform runner), so a regression in rule behavior fails the build.

Package is additive and opt-in.

## Installation (when published)

```bash
dotnet add package SafeWebCore.Analyzers
```

The analyzer will be automatically discovered by the .NET SDK.

## Compatibility

This package does not change runtime behavior of SafeWebCore. It only provides build-time diagnostics. Existing consumers are unaffected unless they reference this package.
