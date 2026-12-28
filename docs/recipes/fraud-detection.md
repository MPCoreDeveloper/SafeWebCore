# Fraud detection (`SafeWebCore.FraudDetection`)

`SafeWebCore.FraudDetection` is an optional, event-driven module that scores client fingerprint signals
(IP country, timezone, browser languages, font probes) and detects scanner / penetration-test traffic.
This recipe shows the recommended wiring and how to react to results.

## 1. Register

```csharp
using SafeWebCore.FraudDetection.Extensions;

builder.Services.AddSafeWebCoreFraudDetection(opts =>
{
    // Recommended for new apps: the neutral, multi-region detector.
    opts.EnableGeoCulturalConsistency = true;
    opts.GeoCulturalConsistency.ExpectedCountries = ["NL", "BE", "DE"];
    opts.GeoCulturalConsistency.InconsistentTimezones = ["Europe/Moscow", "Asia/Shanghai"];
    opts.GeoCulturalConsistency.InconsistentLanguageCodes = ["ru", "zh"];

    // Scanner detection is on by default. To e-mail a SOC, set recipients and register an
    // injectable mail client (see below); otherwise disarm the e-mail check so startup validates.
    opts.PenTestDetection.SendAuthorizationCheckEmail = false;
});
```

The package does **not** depend on `SafeWebCore` itself — add only what you use.

## 2. Build the fingerprint and analyse

```csharp
app.MapPost("/analyze", (HttpContext ctx, IFraudDetector detector) =>
{
    var data = new ClientFingerprintData
    {
        IpAddress = ctx.Connection.RemoteIpAddress?.ToString(),
        SystemTimezone = ctx.Request.Headers["X-Client-Timezone"].FirstOrDefault(),
        AcceptLanguage = ctx.Request.Headers.AcceptLanguage.FirstOrDefault(),
        UserAgent = ctx.Request.Headers.UserAgent.FirstOrDefault(),
        BrowserLanguages = ["ru-RU"], // populate from navigator.languages on the client
        RequestPath = ctx.Request.Path,
    };

    var report = detector.Analyze(data);
    return Results.Ok(report);
});
```

`FraudReport` carries `SuspicionScore`, `Verdict`, `Risk` (`RiskLevel` + score), `RecommendedAction`
and the `Triggers` that fired. Prefer soft mitigations (`Monitor`, `StepUpAuthentication`) over hard blocking.

## 3. React to results (event sink)

```csharp
builder.Services.AddFraudEventSink<MyFraudSink>();

internal sealed class MyFraudSink(ILogger<MyFraudSink> logger) : IFraudEventSink
{
    public void OnFraudEvent(FraudEvent e) =>
        logger.LogInformation("Fraud {Verdict} score={Score}", e.Report.Verdict, e.Report.SuspicionScore);
}
```

A webhook sink is available too: `builder.Services.AddFraudWebhookSink("https://soc.example.com/fraud")`.

## 3b. Ban the address instead of only reacting

A sink can do anything, including turning the verdict into an address ban. `SafeWebCore.FraudDetection.RequestBlocking`
does exactly that, so the next request costs one lookup instead of another analysis:

```csharp
builder.Services.AddSafeWebCoreFraudDetection(o => o.EnablePenTestDetection = true);

builder.Services.AddFraudBanBridge(o =>
{
    o.BanDuration = TimeSpan.FromMinutes(30);
    o.MinimumRiskLevel = RiskLevel.High;   // optional: also ban on risk, not only on BlockRequest
});

app.UseSafeWebCoreRequestBlocking();
```

Triggers: `RecommendedAction.BlockRequest` (on by default), `MinimumRiskLevel`, a detected scanner (on by default) and
`MinimumSuspicionScore`. Authorized pen-tests and bypassed detections are never banned (`SkipAuthorizedPenTests`). The
bridge reads the address from the event fingerprint when present, otherwise from the current request — call
`UseForwardedHeaders()` first behind a proxy. It pulls in the blocking services but never enables fraud detection on its
own. `examples/RequestBlockingDemo` runs the chain end to end.

## 4. Inject your own mail module

Notifications stay injectable and event-driven — never hard-coded:

```csharp
builder.Services.AddPenTestAuthorizationNotificationMailClient<MyMailClient>();
```

`MyMailClient` implements `IPenTestAuthorizationNotificationMailClient`. Set
`PenTestDetection.AuthorizationCheckRecipients` and leave `SendAuthorizationCheckEmail = true`.

## 5. Per-tenant overrides

Implement `IFraudDetectionConfigurationStore` to vary thresholds per tenant at runtime; the detector
resolves options per request through it, so existing global configuration keeps working unchanged.

> A complete, runnable version of everything above lives in
> [`examples/FraudDetectionDemo`](../../examples/FraudDetectionDemo).
