using System.Net;
using RequestBlockingDemo;
using SafeWebCore.Extensions;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Extensions;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.RequestBlocking.Extensions;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Extensions;
using SafeWebCore.RequestBlocking.Options;

var builder = WebApplication.CreateBuilder(args);

// 1. Security headers for the responses that are allowed through.
builder.Services.AddNetSecureHeadersStrictAPlus();

// 2. The blocking rules.
builder.Services.AddSafeWebCoreRequestBlocking(o =>
{
    o.AllowOnlyCountries("NL");
    o.ExcludePaths("/health", "/demo/unban");
    o.BlockUserAgentTokens("sqlmap", "nikto", "masscan", "zgrab");
    o.BlockPaths("/wp-admin*", "xmlrpc.php", "*.php");

    // A browser gets a page, an API call gets the status code only.
    o.UseBlockedHtmlPage(
        "Geen toegang",
        "Deze demo is alleen bereikbaar vanuit Nederland. Gebruik /demo/unban als je jezelf hebt buitengesloten.",
        "mailto:info@example.nl");
    o.ResponseBody = "Blocked ({reason}). Reference: {requestId}.";
    o.EmitBlockReasonHeader = true;

    o.AutoBan.Enabled = true;
    o.AutoBan.Threshold = 5;
    o.AutoBan.CountSuspiciousStatusCodes = true;
});

// Demo-only: the country comes from the X-Demo-Country header instead of a geo-IP database.
builder.Services.AddSafeWebCoreRequestBlockingCountryResolver<DemoCountryResolver>();

// 3. Fraud detection (scanner heuristics only, so the demo stays deterministic) plus the ban bridge.
builder.Services.AddSafeWebCoreFraudDetection(o =>
{
    o.EnableWesternImpersonation = false;
    o.EnableGeoCulturalConsistency = false;
    o.EnablePenTestDetection = true;

    // The demo has no mail relay: without this the default (send an authorization-check e-mail) fails validation
    // because no recipients are configured.
    o.PenTestDetection.SendAuthorizationCheckEmail = false;
});

builder.Services.AddFraudBanBridge(o =>
{
    o.BanDuration = TimeSpan.FromMinutes(2);
    o.MinimumRiskLevel = RiskLevel.High;
});

var app = builder.Build();

// Blocking first: a rejected request then costs one lookup and never reaches the header middleware. The blocked
// page carries inline CSS, which the strict CSP would otherwise refuse to apply.
app.UseSafeWebCoreRequestBlocking();
app.UseNetSecureHeaders();

app.MapGet("/", () => Results.Content(DemoPages.Home, "text/html"));
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/products", () => Results.Ok(new[]
{
    new { Id = 1, Name = "fiets" },
    new { Id = 2, Name = "kaas" }
}));
app.MapGet("/wp-admin", () => Results.Ok("this response is unreachable: the path rule blocks it"));

app.MapGet("/demo/me", (HttpContext context, IIpBanStore banStore, IClientCountryResolver countryResolver) =>
{
    var ip = context.Connection.RemoteIpAddress;
    var country = ip is null ? null : countryResolver.GetCountryCode(ip);

    return Results.Ok(new
    {
        IpAddress = ip?.ToString(),
        Country = country,
        IsBanned = ip is not null && banStore.IsBanned(ip),
        DemoCountryHeader = context.Request.Headers[DemoCountryResolver.CountryHeaderName].ToString()
    });
});

app.MapPost("/demo/fraud", (HttpContext context, IFraudDetector detector) =>
{
    var fingerprint = new ClientFingerprintData
    {
        IpAddress = context.Connection.RemoteIpAddress?.ToString(),
        UserAgent = context.Request.Headers.UserAgent.ToString(),
        RequestMethod = context.Request.Method,
        RequestPath = context.Request.Path,
        RequestHeaders = context.Request.Headers.ToDictionary(
            header => header.Key,
            header => header.Value.ToString(),
            StringComparer.OrdinalIgnoreCase)
    };

    var report = detector.Analyze(fingerprint);

    return Results.Ok(new
    {
        report.Verdict,
        report.RecommendedAction,
        report.SuspicionScore,
        report.Risk,
        report.IsPenTestScannerDetected,
        report.Triggers,
        Hint = report.IsPenTestScannerDetected
            ? "Scanner detected: the bridge banned this address. The next request is blocked with reason AutoBan."
            : "No scanner signal: send X-ZAP-Initiator and User-Agent: OWASP ZAP to trigger one."
    });
});

// Excluded from blocking (see ExcludePaths) so a banned client can always release itself.
app.MapPost("/demo/unban", (HttpContext context, IIpBanStore banStore) =>
{
    var ip = context.Connection.RemoteIpAddress;
    var wasBanned = ip is not null && banStore.Unban(ip);

    return Results.Ok(new { IpAddress = ip?.ToString(), WasBanned = wasBanned });
});

await app.RunAsync();
