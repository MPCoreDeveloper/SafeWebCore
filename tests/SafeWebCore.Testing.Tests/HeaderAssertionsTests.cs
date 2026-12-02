using System.Net;
using SafeWebCore.Testing;

namespace SafeWebCore.Testing.Tests;

/// <summary>
/// Tests for <see cref="HeaderAssertions"/>: the positive paths, the content-header fallback and the
/// failure messages (including the two CSP mode helpers).
/// </summary>
public sealed class HeaderAssertionsTests
{
    private static readonly string[] SecurityHeaderNames =
    [
        "Strict-Transport-Security",
        "X-Frame-Options",
        "X-Content-Type-Options",
        "Referrer-Policy",
        "Permissions-Policy",
        "Cross-Origin-Embedder-Policy",
        "Cross-Origin-Opener-Policy",
        "Cross-Origin-Resource-Policy",
        "Content-Security-Policy"
    ];

    [Fact]
    public void AssertHasSecurityHeadersPassesWhenEveryHeaderIsPresent()
    {
        using var response = CreateResponse(SecurityHeaderNames);

        var exception = Record.Exception(response.AssertHasSecurityHeaders);

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("Strict-Transport-Security")]
    [InlineData("X-Frame-Options")]
    [InlineData("X-Content-Type-Options")]
    [InlineData("Referrer-Policy")]
    [InlineData("Permissions-Policy")]
    [InlineData("Cross-Origin-Embedder-Policy")]
    [InlineData("Cross-Origin-Opener-Policy")]
    [InlineData("Cross-Origin-Resource-Policy")]
    [InlineData("Content-Security-Policy")]
    public void AssertHasSecurityHeadersFailsWhenOneHeaderIsMissing(string missing)
    {
        using var response = CreateResponse(SecurityHeaderNames.Where(name => name != missing).ToArray());

        var exception = Record.Exception(response.AssertHasSecurityHeaders);

        Assert.NotNull(exception);
        Assert.Contains(missing, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertHeaderExistsRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => HeaderAssertions.AssertHeaderExists(null!, "X-Frame-Options"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AssertHeaderExistsRejectsBlankName(string? name)
    {
        using var response = CreateResponse();

        Assert.ThrowsAny<ArgumentException>(() => response.AssertHeaderExists(name!));
    }

    [Fact]
    public void AssertHeaderExistsFindsContentHeaders()
    {
        using var response = CreateResponse();
        response.Content = new StringContent("payload", System.Text.Encoding.UTF8, "text/plain");

        var exception = Record.Exception(() => response.AssertHeaderExists("Content-Type"));

        Assert.Null(exception);
    }

    [Fact]
    public void AssertHeaderExistsFailsForMissingHeader()
    {
        using var response = CreateResponse();

        var exception = Record.Exception(() => response.AssertHeaderExists("Document-Policy"));

        Assert.NotNull(exception);
        Assert.Contains("Document-Policy", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertHasCspEnforceModePassesForEnforceOnly()
    {
        using var response = CreateResponse("Content-Security-Policy");

        Assert.Null(Record.Exception(response.AssertHasCspEnforceMode));
    }

    [Fact]
    public void AssertHasCspEnforceModeFailsWhenReportOnlyIsPresent()
    {
        using var response = CreateResponse("Content-Security-Policy", "Content-Security-Policy-Report-Only");

        var exception = Record.Exception(response.AssertHasCspEnforceMode);

        Assert.NotNull(exception);
        Assert.Contains("report-only", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AssertHasCspEnforceModeFailsWhenEnforceIsMissing()
    {
        using var response = CreateResponse("Content-Security-Policy-Report-Only");

        var exception = Record.Exception(response.AssertHasCspEnforceMode);

        Assert.NotNull(exception);
        Assert.Contains("enforce mode", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AssertHasCspEnforceModeFailsWhenNeitherHeaderIsPresent()
    {
        using var response = CreateResponse();

        var exception = Record.Exception(response.AssertHasCspEnforceMode);

        Assert.NotNull(exception);
        Assert.Contains("enforce mode", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AssertHasCspReportOnlyModePassesWhenPresent()
    {
        using var response = CreateResponse("Content-Security-Policy-Report-Only");

        Assert.Null(Record.Exception(response.AssertHasCspReportOnlyMode));
    }

    [Fact]
    public void AssertHasCspReportOnlyModeFailsWhenMissing()
    {
        using var response = CreateResponse("Content-Security-Policy");

        var exception = Record.Exception(response.AssertHasCspReportOnlyMode);

        Assert.NotNull(exception);
        Assert.Contains("Content-Security-Policy-Report-Only", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertHasSecurityHeadersRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => HeaderAssertions.AssertHasSecurityHeaders(null!));
    }

    [Fact]
    public void AssertHasCspEnforceModeRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => HeaderAssertions.AssertHasCspEnforceMode(null!));
    }

    [Fact]
    public void AssertHasCspReportOnlyModeRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => HeaderAssertions.AssertHasCspReportOnlyMode(null!));
    }

    [Fact]
    public void AssertHeaderValuePassesForMatchingValue()
    {
        using var response = CreateResponse("X-Robots-Tag");
        response.Headers.Remove("X-Robots-Tag");
        response.Headers.TryAddWithoutValidation("X-Robots-Tag", "noindex");

        Assert.Null(Record.Exception(() => response.AssertHeaderValue("X-Robots-Tag", "noindex")));
    }

    [Fact]
    public void AssertHeaderValuePassesForOneOfMultipleValues()
    {
        using var response = CreateResponse();
        string[] values = ["noindex", "nofollow"];
        response.Headers.TryAddWithoutValidation("X-Robots-Tag", values);

        Assert.Null(Record.Exception(() => response.AssertHeaderValue("X-Robots-Tag", "nofollow")));
    }

    [Fact]
    public void AssertHeaderValueFailsForDifferentValue()
    {
        using var response = CreateResponse();
        response.Headers.TryAddWithoutValidation("X-Robots-Tag", "noindex");

        var exception = Record.Exception(() => response.AssertHeaderValue("X-Robots-Tag", "nofollow"));

        Assert.NotNull(exception);
        Assert.Contains("noindex", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("no header", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertHeaderValueListsAllFoundValuesInTheFailureMessage()
    {
        using var response = CreateResponse();
        string[] values = ["noindex", "nofollow"];
        response.Headers.TryAddWithoutValidation("X-Robots-Tag", values);

        var exception = Record.Exception(() => response.AssertHeaderValue("X-Robots-Tag", "nositelinkssearchbox"));

        Assert.NotNull(exception);
        Assert.Contains("'noindex, nofollow'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertHeaderValueFailsWhenHeaderIsMissing()
    {
        using var response = CreateResponse();

        var exception = Record.Exception(() => response.AssertHeaderValue("X-Robots-Tag", "noindex"));

        Assert.NotNull(exception);
        Assert.Contains("no header", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertHeaderValueFindsContentHeaders()
    {
        using var response = CreateResponse();
        response.Content = new StringContent("payload", System.Text.Encoding.UTF8, "text/plain");

        Assert.Null(Record.Exception(() => response.AssertHeaderValue("Content-Type", "text/plain; charset=utf-8")));
    }

    [Fact]
    public void AssertHeaderValueRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => HeaderAssertions.AssertHeaderValue(null!, "X-Robots-Tag", "noindex"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AssertHeaderValueRejectsBlankName(string? name)
    {
        using var response = CreateResponse();

        Assert.ThrowsAny<ArgumentException>(() => response.AssertHeaderValue(name!, "noindex"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AssertHeaderValueRejectsBlankExpectedValue(string? expected)
    {
        using var response = CreateResponse("X-Robots-Tag");

        Assert.ThrowsAny<ArgumentException>(() => response.AssertHeaderValue("X-Robots-Tag", expected!));
    }

    [Fact]
    public void AssertHasNoHeaderPassesWhenAbsent()
    {
        using var response = CreateResponse();

        Assert.Null(Record.Exception(() => response.AssertHasNoHeader("Server")));
    }

    [Fact]
    public void AssertHasNoHeaderFailsWhenPresent()
    {
        using var response = CreateResponse("Server");

        var exception = Record.Exception(() => response.AssertHasNoHeader("Server"));

        Assert.NotNull(exception);
        Assert.Contains("Server", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertHasNoHeaderFailsForContentHeader()
    {
        using var response = CreateResponse();
        response.Content = new StringContent("payload", System.Text.Encoding.UTF8, "text/plain");

        Assert.NotNull(Record.Exception(() => response.AssertHasNoHeader("Content-Type")));
    }

    [Fact]
    public void AssertHasNoHeaderRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => HeaderAssertions.AssertHasNoHeader(null!, "Server"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AssertHasNoHeaderRejectsBlankName(string? name)
    {
        using var response = CreateResponse();

        Assert.ThrowsAny<ArgumentException>(() => response.AssertHasNoHeader(name!));
    }

    private static HttpResponseMessage CreateResponse(params string[] headerNames)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        foreach (var name in headerNames)
        {
            response.Headers.TryAddWithoutValidation(name, "value");
        }

        return response;
    }
}
