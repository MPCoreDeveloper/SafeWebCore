using SafeWebCore.FraudDetection.Models;

namespace FraudDetectionDemo;

/// <summary>
/// Builds the <see cref="ClientFingerprintData"/> the demo detectors need from the incoming request signals.
/// </summary>
internal static class FraudFingerprintFactory
{
    public static ClientFingerprintData FromRequest(HttpContext context)
    {
        var headers = context.Request.Headers;

        return new ClientFingerprintData
        {
            IpAddress = context.Connection.RemoteIpAddress?.ToString(),
            ResolvedCountryCode = headers["X-Client-Country"].FirstOrDefault(),
            SystemTimezone = headers["X-Client-Timezone"].FirstOrDefault(),
            AcceptLanguage = headers.AcceptLanguage.FirstOrDefault(),
            UserAgent = headers.UserAgent.FirstOrDefault(),
            BrowserLanguages = SplitLanguages(headers["X-Client-Languages"].FirstOrDefault()),
            RequestPath = context.Request.Path,
            RequestMethod = context.Request.Method,
            RequestHeaders = headers.ToDictionary(
                h => h.Key,
                h => h.Value.ToString(),
                StringComparer.OrdinalIgnoreCase),
        };
    }

    private static IReadOnlyList<string> SplitLanguages(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}
