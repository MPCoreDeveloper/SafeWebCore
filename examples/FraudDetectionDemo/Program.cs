using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Extensions;
using FraudDetectionDemo;
using SafeWebCore.FraudDetection.Models;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------------------------------------------------
// 1. Register fraud detection with the neutral geo-cultural detector
//    (recommended for new apps). Configure the region your service serves.
// -----------------------------------------------------------------------
builder.Services.AddSafeWebCoreFraudDetection(opts =>
{
    opts.EnableGeoCulturalConsistency = true;
    opts.EnableWesternImpersonation = false;

    opts.GeoCulturalConsistency.ExpectedCountries = ["NL", "BE", "DE"];
    opts.GeoCulturalConsistency.InconsistentTimezones =
        ["Europe/Moscow", "Asia/Shanghai", "Asia/Kolkata"];
    opts.GeoCulturalConsistency.InconsistentLanguageCodes = ["ru", "zh", "hi"];

    // A real app that wants scanner e-mail alerts sets recipients and registers an
    // IPenTestAuthorizationNotificationMailClient via AddPenTestAuthorizationNotificationMailClient.
    // This demo disarms the e-mail check so it starts with no external dependencies.
    opts.PenTestDetection.SendAuthorizationCheckEmail = false;
});

// 2. A custom sink reacts to every analysis (logging, metrics, webhooks, ...).
//    Keep it injectable and event-driven so consumers can plug in their own mail module.
builder.Services.AddFraudEventSink<ConsoleFraudEventSink>();

var app = builder.Build();

// 3. Analyse endpoint: build the fingerprint from request signals and run the detector.
app.MapPost("/analyze", (HttpContext ctx, IFraudDetector detector) =>
{
    var data = FraudFingerprintFactory.FromRequest(ctx);
    return Results.Ok(detector.Analyze(data));
});

// 4. Scanner-friendly example: a request with scanner signals is flagged too.
app.MapGet("/scan-probe", (HttpContext ctx, IFraudDetector detector) =>
    Results.Ok(detector.Analyze(FraudFingerprintFactory.FromRequest(ctx))));

app.MapGet("/", () => Results.Text(
    """
    SafeWebCore.FraudDetection demo
    -------------------------------
    POST /analyze with these headers to try a verdict:
      X-Client-Timezone: Europe/Moscow
      X-Client-Languages: ru-RU
      Accept-Language:    ru-RU,ru;q=0.9

    Example:
      curl -s -X POST http://localhost:5000/analyze \
        -H "X-Client-Timezone: Europe/Moscow" \
        -H "X-Client-Languages: ru-RU" \
        -H "Accept-Language: ru-RU,ru;q=0.9"
    """,
    "text/plain"));

await app.RunAsync();
