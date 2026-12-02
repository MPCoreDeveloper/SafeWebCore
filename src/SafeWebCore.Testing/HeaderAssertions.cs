using System.Net.Http;
using Xunit;

namespace SafeWebCore.Testing;

/// <summary>
/// Extension methods for asserting common SafeWebCore security headers on HTTP responses.
/// </summary>
public static class HeaderAssertions
{
    /// <summary>
    /// Asserts that the most important security headers are present.
    /// </summary>
    public static void AssertHasSecurityHeaders(this HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        response.AssertHeaderExists("Strict-Transport-Security");
        response.AssertHeaderExists("X-Frame-Options");
        response.AssertHeaderExists("X-Content-Type-Options");
        response.AssertHeaderExists("Referrer-Policy");
        response.AssertHeaderExists("Permissions-Policy");
        response.AssertHeaderExists("Cross-Origin-Embedder-Policy");
        response.AssertHeaderExists("Cross-Origin-Opener-Policy");
        response.AssertHeaderExists("Cross-Origin-Resource-Policy");
        response.AssertHeaderExists("Content-Security-Policy");
    }

    /// <summary>
    /// Asserts that a specific header exists.
    /// </summary>
    public static void AssertHeaderExists(this HttpResponseMessage response, string headerName)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(headerName);

        // TryGetValues is used instead of Contains: HttpResponseHeaders.Contains throws for a
        // content-only header name such as 'Content-Type', which made the content-header support
        // unreachable. TryGetValues reports "absent" instead of throwing.
        bool exists = GetHeaderValues(response, headerName) is not null;

        Assert.True(exists, $"Expected header '{headerName}' to be present, but it was not found.");
    }

    /// <summary>
    /// Asserts that the response contains Content-Security-Policy in enforce mode.
    /// </summary>
    public static void AssertHasCspEnforceMode(this HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        bool hasEnforce = GetHeaderValues(response, "Content-Security-Policy") is not null;
        bool hasReportOnly = GetHeaderValues(response, "Content-Security-Policy-Report-Only") is not null;

        Assert.True(hasEnforce, "Expected 'Content-Security-Policy' header (enforce mode), but it was not found.");
        Assert.False(hasReportOnly, "Response is in report-only mode, but enforce mode was expected.");
    }

    /// <summary>
    /// Asserts that the response contains Content-Security-Policy-Report-Only.
    /// </summary>
    public static void AssertHasCspReportOnlyMode(this HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        Assert.True(
            GetHeaderValues(response, "Content-Security-Policy-Report-Only") is not null,
            "Expected 'Content-Security-Policy-Report-Only' header, but it was not found.");
    }

    /// <summary>
    /// Asserts that a specific header is present and that one of its values equals <paramref name="expectedValue"/>.
    /// </summary>
    public static void AssertHeaderValue(this HttpResponseMessage response, string headerName, string expectedValue)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(headerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedValue);

        var values = GetHeaderValues(response, headerName);
        bool matches = values is not null
            && Array.Exists(values, value => string.Equals(value, expectedValue, StringComparison.Ordinal));

        Assert.True(
            matches,
            $"Expected header '{headerName}' to include the value '{expectedValue}', but found {(values is null ? "no header" : $"'{string.Join(", ", values)}'")}.");
    }

    /// <summary>
    /// Asserts that a specific header is absent from both the response and its content headers.
    /// </summary>
    public static void AssertHasNoHeader(this HttpResponseMessage response, string headerName)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(headerName);

        bool exists = GetHeaderValues(response, headerName) is not null;

        Assert.False(exists, $"Expected header '{headerName}' to be absent, but it was present.");
    }

    private static string[]? GetHeaderValues(HttpResponseMessage response, string headerName)
        => ResponseHeaderReader.TryGetValues(response, headerName);
}
