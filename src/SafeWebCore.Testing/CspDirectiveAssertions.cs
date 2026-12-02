using System.Net.Http;
using Xunit;

namespace SafeWebCore.Testing;

/// <summary>
/// Assertions for individual directives inside the <c>Content-Security-Policy</c> header.
/// </summary>
public static class CspDirectiveAssertions
{
    /// <summary>
    /// Asserts that the CSP header contains <paramref name="directive"/> with exactly <paramref name="expectedValue"/>.
    /// Use an empty expected value for a boolean directive such as <c>upgrade-insecure-requests</c>.
    /// </summary>
    public static void AssertCspDirective(this HttpResponseMessage response, string directive, string expectedValue)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(directive);
        ArgumentNullException.ThrowIfNull(expectedValue);

        var csp = GetCspValue(response);
        Assert.False(string.IsNullOrEmpty(csp), "Expected a CSP header to be present.");

        var actual = FindDirectiveValue(csp, directive);
        Assert.True(
            actual is not null,
            $"Expected the CSP header to contain the directive '{directive}', but it was not found.");
        Assert.Equal(expectedValue, actual);
    }

    /// <summary>
    /// Asserts that the CSP header does not contain <paramref name="directive"/>. A missing CSP header passes.
    /// </summary>
    public static void AssertHasNoCspDirective(this HttpResponseMessage response, string directive)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentException.ThrowIfNullOrWhiteSpace(directive);

        var csp = GetCspValue(response);
        if (string.IsNullOrEmpty(csp))
        {
            return;
        }

        Assert.True(
            FindDirectiveValue(csp, directive) is null,
            $"Expected the CSP header not to contain the directive '{directive}', but it was present.");
    }

    private static string? FindDirectiveValue(string csp, string directive)
    {
        foreach (var part in csp.Split(';'))
        {
            var trimmed = part.Trim();
            var separator = trimmed.IndexOf(' ');
            var name = separator < 0 ? trimmed : trimmed[..separator];

            if (!string.Equals(name, directive, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return separator < 0 ? string.Empty : trimmed[(separator + 1)..].Trim();
        }

        return null;
    }

    private static string? GetCspValue(HttpResponseMessage response)
    {
        var values = ResponseHeaderReader.TryGetValues(response, "Content-Security-Policy")
            ?? ResponseHeaderReader.TryGetValues(response, "Content-Security-Policy-Report-Only");

        return values is null ? null : string.Join(" ", values);
    }
}
