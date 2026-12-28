# RequestBlockingDemo

A runnable ASP.NET Core app that shows the whole request-blocking chain, including the fraud-to-ban bridge:

- `SafeWebCore.RequestBlocking` — country, user-agent and path rules, a browser page next to a status code for
  API calls, an opt-in auto-ban and excluded paths.
- `SafeWebCore.FraudDetection` — the scanner heuristics, driven by a real `IFraudDetector.Analyze(...)` call.
- `SafeWebCore.FraudDetection.RequestBlocking` — the bridge that turns a fraud verdict into an actual ban.
- `SafeWebCore` — the strict A+ security headers on every allowed response.

Everything runs locally: no geo-IP database, no edge provider, no external service.

## Run it

```bash
cd examples/RequestBlockingDemo
dotnet run -f net10.0     # or -f net11.0
```

The app listens on `http://localhost:60292` (see `Properties/launchSettings.json`).

## Walkthrough

```bash
# 1. Allowed: you are in NL (the demo resolver's default)
curl -i http://localhost:60292/api/products

# 2. Pretend to be in the US, as a browser: 403 + the HTML page
curl -i -H "X-Demo-Country: US" -H "Accept: text/html" http://localhost:60292/

# 3. Same client, as an API call: 403 + the plain-text body, no HTML
curl -i -H "X-Demo-Country: US" -H "Accept: application/json" http://localhost:60292/api/products

# 4. A path rule: /wp-admin* is blocked, /health is never blocked
curl -i http://localhost:60292/wp-admin
curl -i http://localhost:60292/health

# 5. Scanner signal -> the detector recommends BlockRequest -> the bridge bans your IP
curl -i -X POST -H "User-Agent: OWASP ZAP" -H "X-ZAP-Initiator: 1" http://localhost:60292/demo/fraud

# 6. Now blocked for everything (reason AutoBan)
curl -i http://localhost:60292/demo/me

# 7. Release yourself: /demo/unban is on the exclude list, so it always works
curl -i -X POST http://localhost:60292/demo/unban
```

Expected results:

| Step | Result |
|------|--------|
| 1 | `200` with the JSON array and the A+ security headers |
| 2 | `403`, `Content-Type: text/html`, `X-SafeWebCore-Blocked: Country`, the page body |
| 3 | `403`, `X-SafeWebCore-Blocked: Country`, `Blocked (Country). Reference: …` |
| 4 | `403` for `/wp-admin`, `200` for `/health` |
| 5 | `200` with `isPenTestScannerDetected: true` and the `scanner_*` triggers |
| 6 | `403`, `X-SafeWebCore-Blocked: AutoBan` |
| 7 | `200` with `wasBanned: true`; the next request is allowed again |

The ban lasts **two minutes** (`BanDuration` in `Program.cs`), and the demo shares one ban store, so your browser
is banned too after step 5. Step 7 is the way back.

## Two deliberate choices worth copying

**Blocking runs before the security headers.** `app.UseSafeWebCoreRequestBlocking()` is registered before
`app.UseNetSecureHeaders()`, so a blocked request never reaches the header middleware. That matters because the
blocked page carries inline CSS, which the strict CSP (`style-src 'nonce-…'`) would otherwise refuse to apply. The
allowed responses still get the full A+ header set.

**The country resolver is demo-only.** `DemoCountryResolver` reads `X-Demo-Country` (default `NL`) so the demo works
without a geo-IP database or a trusted edge header. A client can set any header, so this must never ship: use
`UseCountryHeader("CF-IPCountry", …)` with `TrustedProxyIpRanges`, or your own `IClientCountryResolver` behind
`AddSafeWebCoreRequestBlockingCountryResolver<T>()`.

## Files

| File | Purpose |
|------|---------|
| `Program.cs` | Registration, pipeline order, and the `/demo/*` endpoints |
| `DemoCountryResolver.cs` | The demo-only `IClientCountryResolver` |
| `DemoPages.cs` | The home page (plain HTML, CSP-safe) |
| `Properties/launchSettings.json` | The demo URL and environment |

Also see `docs/recipes/block-attackers.md` (incident playbook) and chapter 22 of the manual.
