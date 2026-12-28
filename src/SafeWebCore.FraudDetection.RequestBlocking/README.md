# SafeWebCore.FraudDetection.RequestBlocking

Optional bridge between `SafeWebCore.FraudDetection` and `SafeWebCore.RequestBlocking`.

**Current version:** 1.0.0

`SafeWebCore.FraudDetection` analyses a request and *recommends* `BlockRequest`. This package makes that
recommendation real: the client address is banned in the `IIpBanStore` that the blocking middleware already
consults, so the next request costs one lookup instead of another analysis.

```csharp
// Fraud detection: the scanner/geo signals you already use
builder.Services.AddSafeWebCoreFraudDetection(o => o.EnablePenTestDetection = true);

// The bridge: a verdict becomes a ban
builder.Services.AddFraudBanBridge(o =>
{
    o.BanDuration = TimeSpan.FromMinutes(30);
    o.MinimumRiskLevel = RiskLevel.High;   // optional extra trigger
});

// The blocking middleware that enforces the ban
app.UseSafeWebCoreRequestBlocking();
```

---

## What it adds

- 🔗 **A `IFraudEventSink` that bans** — `FraudBanEventSink` reacts to every `FraudEvent`; no detector code changes
  and no new detection logic.
- 🎯 **Four independent triggers** — `RecommendedAction.BlockRequest` (default on), a minimum `RiskLevel`, a detected
  scanner (default on), or a minimum `SuspicionScore`.
- 🧪 **Authorized penetration tests are never banned** — `IsAuthorizedPenTest` and `IsDetectionBypassed` are skipped
  by default, so a signed-off test does not lose its access halfway through.
- 🌐 **The address, honestly resolved** — the event fingerprint when it is present, otherwise the current request
  (`IHttpContextAccessor`). Never invented, never the proxy: call `UseForwardedHeaders()` first.
- 📝 **Structured logging** — one `Warning` per ban (`FraudBan`, EventId `4001`) with IP, reason, score, risk and
  duration; a `Debug` line (`4002`) when no address is available.
- ✅ **Fail-fast validation** — a bridge whose every trigger is off, or a ban duration of zero, stops at startup.

---

## Install

```bash
dotnet add package SafeWebCore.FraudDetection.RequestBlocking
```

Targets `net10.0` and `net11.0`, and references both companion packages.

---

## Registration

| Overload | Use |
|----------|-----|
| `AddFraudBanBridge()` | Defaults: ban on `BlockRequest` and on a detected scanner, for one hour |
| `AddFraudBanBridge(o => { ... })` | Configure in code |
| `AddFraudBanBridge(configuration)` | Bind from `SafeWebCore:FraudDetection:RequestBlocking` |

The bridge registers the blocking services (`IIpBanStore`, options, validation) because it bans through them, and
appends itself to the fraud event dispatcher. It deliberately does **not** register `SafeWebCore.FraudDetection`:
call `AddSafeWebCoreFraudDetection(...)` yourself so the detector's options stay an explicit choice.

---

## Options — `FraudBanBridgeOptions`

| Option | Default | Meaning |
|--------|---------|---------|
| `Enabled` | `true` | Keep the registration, disable all bans |
| `BanDuration` | `01:00:00` | How long the address stays banned |
| `BanOnBlockRequest` | `true` | Ban when the detector recommends `BlockRequest` |
| `MinimumRiskLevel` | `null` (off) | Also ban at this `RiskLevel` or higher (`Unclassified` counts as highest) |
| `BanDetectedScanners` | `true` | Ban when the scanner/pen-test heuristics fired |
| `MinimumSuspicionScore` | `0` (off) | Also ban at this suspicion score or higher |
| `SkipAuthorizedPenTests` | `true` | Never ban an authorized pen-test or a bypassed detection |

Trigger order (the first match is logged as the reason): `BlockRequest`, `Risk=<level>`, `Scanner`, `Score=<n>`.

```json
{
  "SafeWebCore": {
    "FraudDetection": {
      "RequestBlocking": {
        "Enabled": true,
        "BanDuration": "00:30:00",
        "BanOnBlockRequest": true,
        "MinimumRiskLevel": "High",
        "BanDetectedScanners": true,
        "SkipAuthorizedPenTests": true
      }
    }
  }
}
```

---

## What happens on a ban

1. The detector produces a `FraudReport` with a matching trigger.
2. `FraudBanEventSink` resolves the client address and calls `IIpBanStore.Ban(address, BanDuration)`.
3. The next request from that address is rejected by `RequestBlockingMiddleware` with `BlockReason.AutoBan`
   (status `403` by default, or a page for browsers when `UseHtmlPageForBrowsers` is enabled).
4. The ban expires by itself after `BanDuration`; `IIpBanStore.Unban(address)` releases it immediately.

Read it back in `/safewebcore`-style diagnostics of your own, or through the `safewebcore.blocked_requests_total`
counter (`reason="AutoBan"`).

---

## Notes

- **One ban store, two consumers.** The sink and the middleware share `IIpBanStore`. Replace the default
  `InMemoryIpBanStore` with a distributed implementation when you run several instances, otherwise each instance
  bans on its own.
- **Address resolution is a real decision.** The detectors intentionally do not put the fingerprint on the event
  (privacy), so in a web request the address comes from the connection. Behind a proxy, `UseForwardedHeaders()`
  must run before the detector, or you will ban your proxy.
- **Still not a WAF.** A ban happens after the analysis; an edge rule prevents the request from reaching you at
  all. Use [the incident playbook](../../docs/recipes/block-attackers.md) in that order.
- **The manual** has the full walkthrough in chapter 22 (`docs/manual/src/22-request-blocking.md`), and
  `examples/RequestBlockingDemo` runs the whole chain end to end.
