# SafeWebCore 1.10.0 — typed Permissions-Policy coverage, HTTPS-only HSTS, and a tenth analyzer rule

**One-liner:** SafeWebCore 1.10.0 keeps the A+ out-of-the-box posture and adds what modern apps actually need — full Permissions-Policy coverage, an opt-in "no HSTS over plain HTTP" switch, and a build-time guard against a broken COEP/CORP combination. Fully backward compatible: every change is additive or opt-in.

## What is new

### 16 more Permissions-Policy capabilities (29 → 45)

`PermissionsFeature` now covers the current registry, so you configure them typed instead of by string:
`clipboard-read`, `clipboard-write`, `gamepad`, `window-management`, `identity-credentials-get`, `local-fonts`,
`compute-pressure`, `storage-access`, `browsing-topics`, `keyboard-map`, `speaker-selection`, `otp-credentials`,
`bluetooth`, `attribution-reporting` and the two `private-state-token-*` capabilities.

```csharp
builder.Services.AddNetSecureHeaders(opts => opts.PermissionsPolicyValue =
    new PermissionsPolicyBuilder()
        .Disable(PermissionsFeature.Camera)
        .Disable(PermissionsFeature.ClipboardRead)
        .AllowSelf(PermissionsFeature.Geolocation)
        .Build());
```

### HSTS only where it means something

`NetSecureHeadersOptions.EmitHstsOnlyOverHttps` (default `false`) stops `Strict-Transport-Security` from being
emitted on plain-HTTP requests — one line for dev boxes, HTTP-only health probes and reverse-proxy setups that
cache the header.

### SafeWebCore.Analyzers 1.0.0-preview.7 — ten rules

New **SWC010**: `Cross-Origin-Embedder-Policy: require-corp` while `Cross-Origin-Resource-Policy` is explicitly
disabled — the classic combination that silently blocks every cross-origin subresource without a CORP header.
Ten build-time rules now catch registration mistakes, report-only leaks, weak HSTS, permissive `object-src`,
`unsafe-none` COOP, an empty Permissions-Policy and this COEP/CORP mismatch.

### SafeWebCore.Testing 1.0.0-preview.8

New `AssertHeaderValue`, `AssertHasNoHeader`, `AssertCspDirective` and `AssertHasNoCspDirective`, plus a fix:
`AssertHeaderExists` no longer throws for content headers such as `Content-Type`.

### Companion fixes and maintenance

- `SafeWebCore.JwtBearer` **1.1.1** tracks `Microsoft.AspNetCore.Authentication.JwtBearer` **10.0.15** on .NET 10.
- `SafeWebCore.FraudDetection` **1.2.0** now requires an absolute **http(s)** webhook URL — a cross-platform fix for
  Unix, where `/relative/path` parses as an absolute `file://` URI (and a `file:` webhook is never what you want).

## Quality you can rely on

- **1592 tests** green across `net10.0` and `net11.0`; build with 0 warnings.
- **Mutation scores:** core 89.18 %, FraudDetection 93.00 %, JwtBearer 93.57 %, Analyzers 90.67 %,
  Testing 96.62 % — remaining survivors are equivalent and documented in `docs/development/mutation-testing.md`.
- **SonarCloud:** only the seven documented, accepted `Won't fix` findings; no new issues.
- **Manual** rebuilt for 1.10.0: PDF and single-file Markdown (22 chapters).

## Upgrade

```bash
dotnet add package SafeWebCore --version 1.10.0
dotnet add package SafeWebCore.Analyzers --prerelease   # 1.0.0-preview.7
dotnet add package SafeWebCore.Testing --prerelease     # 1.0.0-preview.8
```

No default, preset or configuration path changed — upgrade and keep shipping. If you already run
`AddNetSecureHeadersStrictAPlus()`, you get the same A+ headers plus the new analyzer rule for free.

## Links

- Manual (PDF): [`docs/SafeWebCore-Manual-1.10.0.pdf`](docs/SafeWebCore-Manual-1.10.0.pdf)
- Manual (single-file Markdown): [`docs/manual/SafeWebCore-Manual-1.10.0.md`](docs/manual/SafeWebCore-Manual-1.10.0.md)
- Full changelog: [`CHANGELOG.md`](CHANGELOG.md)
