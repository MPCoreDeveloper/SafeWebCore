# SafeWebCore.FraudDetection – demo

A runnable ASP.NET Core minimal API that shows how to wire `SafeWebCore.FraudDetection` end to end:
register the detector, build a `ClientFingerprintData` from request signals, call
`IFraudDetector.Analyze(...)`, and react to the result through a custom `IFraudEventSink`.

## Run

```bash
cd examples/FraudDetectionDemo
dotnet run
```

Open `http://localhost:60342/` for usage, then try a request that should score high:

```bash
curl -s -X POST http://localhost:60342/analyze \
  -H "X-Client-Timezone: Europe/Moscow" \
  -H "X-Client-Languages: ru-RU" \
  -H "Accept-Language: ru-RU,ru;q=0.9"
```

The JSON response is the `FraudReport` (`SuspicionScore`, `Verdict`, `Risk`, `RecommendedAction`,
`Triggers`). The same report is published to the `ConsoleFraudEventSink` (visible in the console log).

## What it demonstrates

| Concept | Where |
|---------|-------|
| Neutral geo-cultural detector configuration | `AddSafeWebCoreFraudDetection(opts => …)` in `Program.cs` |
| Building the fingerprint from request signals | `FraudFingerprintFactory.FromRequest` |
| Running a scan and returning the report | `POST /analyze` |
| Reacting to results via an event sink | `ConsoleFraudEventSink` + `AddFraudEventSink<T>()` |
| Injectable notifications (no hard-coded mail client) | `PenTestDetection` comment in `Program.cs` |

> [!NOTE]
> This demo disables the pen-test e-mail check (`SendAuthorizationCheckEmail = false`) so it starts
> without recipients or a mail client. In a real app, set `AuthorizationCheckRecipients` and register
> an `IPenTestAuthorizationNotificationMailClient` with `AddPenTestAuthorizationNotificationMailClient<T>()`.
> See [docs/recipes/fraud-detection.md](../../docs/recipes/fraud-detection.md) for the full guide.
