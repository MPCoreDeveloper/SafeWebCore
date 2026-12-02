using System.Net;
using SafeWebCore.Testing;

namespace SafeWebCore.Testing.Tests;

/// <summary>
/// Tests for <see cref="CspDirectiveAssertions"/>: exact value matching, boolean directives, the
/// report-only header, the absence assertion and the guards.
/// </summary>
public sealed class CspDirectiveAssertionsTests
{
    [Fact]
    public void AssertCspDirectivePassesForExactValue()
    {
        using var response = CreateCspResponse("default-src 'none'; script-src 'self' 'nonce-abc'");

        Assert.Null(Record.Exception(() => response.AssertCspDirective("script-src", "'self' 'nonce-abc'")));
    }

    [Fact]
    public void AssertCspDirectivePassesForBooleanDirective()
    {
        using var response = CreateCspResponse("default-src 'none'; upgrade-insecure-requests");

        Assert.Null(Record.Exception(() => response.AssertCspDirective("upgrade-insecure-requests", string.Empty)));
    }

    [Fact]
    public void AssertCspDirectiveMatchesTheNameCaseInsensitively()
    {
        using var response = CreateCspResponse("Script-Src 'self'");

        Assert.Null(Record.Exception(() => response.AssertCspDirective("script-src", "'self'")));
    }

    [Fact]
    public void AssertCspDirectiveReadsTheReportOnlyHeader()
    {
        using var response = CreateCspResponse("img-src 'self'", "Content-Security-Policy-Report-Only");

        Assert.Null(Record.Exception(() => response.AssertCspDirective("img-src", "'self'")));
    }

    [Fact]
    public void AssertCspDirectiveFailsWhenDirectiveIsMissing()
    {
        using var response = CreateCspResponse("default-src 'none'");

        var exception = Record.Exception(() => response.AssertCspDirective("object-src", "'none'"));

        Assert.NotNull(exception);
        Assert.Contains("object-src", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertCspDirectiveFailsForDifferentValue()
    {
        using var response = CreateCspResponse("object-src 'self'");

        var exception = Record.Exception(() => response.AssertCspDirective("object-src", "'none'"));

        Assert.NotNull(exception);
        Assert.Contains("'none'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'self'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertCspDirectiveFailsWithoutCspHeader()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);

        var exception = Record.Exception(() => response.AssertCspDirective("default-src", "'none'"));

        Assert.NotNull(exception);
        Assert.Contains("CSP header", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertCspDirectivePrefersTheEnforceHeader()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.TryAddWithoutValidation("Content-Security-Policy", "object-src 'none'");
        response.Headers.TryAddWithoutValidation("Content-Security-Policy-Report-Only", "script-src 'self'");

        Assert.Null(Record.Exception(() => response.AssertCspDirective("object-src", "'none'")));
        Assert.NotNull(Record.Exception(() => response.AssertCspDirective("script-src", "'self'")));
    }

    [Fact]
    public void DirectivesAreNotAssembledAcrossSeparateHeaderValues()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        string[] values = ["default-src 'none'", "script-src 'self'"];
        response.Headers.TryAddWithoutValidation("Content-Security-Policy", values);

        // The two header values are space-joined, so the first directive carries the whole remainder.
        Assert.Null(Record.Exception(() => response.AssertCspDirective("default-src", "'none' script-src 'self'")));
    }

    [Fact]
    public void AssertHasNoCspDirectivePassesWhenHeaderIsMissing()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);

        Assert.Null(Record.Exception(() => response.AssertHasNoCspDirective("object-src")));
    }

    [Fact]
    public void AssertHasNoCspDirectivePassesWhenDirectiveIsAbsent()
    {
        using var response = CreateCspResponse("default-src 'none'");

        Assert.Null(Record.Exception(() => response.AssertHasNoCspDirective("object-src")));
    }

    [Fact]
    public void AssertHasNoCspDirectiveFailsWhenDirectiveIsPresent()
    {
        using var response = CreateCspResponse("object-src 'self'");

        var exception = Record.Exception(() => response.AssertHasNoCspDirective("object-src"));

        Assert.NotNull(exception);
        Assert.Contains("object-src", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertCspDirectiveRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => CspDirectiveAssertions.AssertCspDirective(null!, "default-src", "'none'"));
        Assert.Throws<ArgumentNullException>(() => CspDirectiveAssertions.AssertHasNoCspDirective(null!, "default-src"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AssertCspDirectiveRejectsBlankDirective(string? directive)
    {
        using var response = CreateCspResponse("default-src 'none'");

        Assert.ThrowsAny<ArgumentException>(() => response.AssertCspDirective(directive!, "'none'"));
        Assert.ThrowsAny<ArgumentException>(() => response.AssertHasNoCspDirective(directive!));
    }

    [Fact]
    public void AssertCspDirectiveRejectsNullExpectedValue()
    {
        using var response = CreateCspResponse("default-src 'none'");

        Assert.Throws<ArgumentNullException>(() => response.AssertCspDirective("default-src", null!));
    }

    private static HttpResponseMessage CreateCspResponse(
        string value,
        string headerName = "Content-Security-Policy")
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.TryAddWithoutValidation(headerName, value);
        return response;
    }
}
