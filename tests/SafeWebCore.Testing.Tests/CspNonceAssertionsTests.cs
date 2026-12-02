using System.Net;
using SafeWebCore.Testing;

namespace SafeWebCore.Testing.Tests;

/// <summary>
/// Tests for <see cref="CspNonceAssertions"/>: both CSP header names, the missing-header paths and the
/// negative assertion.
/// </summary>
public sealed class CspNonceAssertionsTests
{
    [Fact]
    public void AssertHasNonceInCspPassesForEnforceHeader()
    {
        using var response = CreateResponse("Content-Security-Policy", "default-src 'self'; script-src 'nonce-abc123'");

        Assert.Null(Record.Exception(response.AssertHasNonceInCsp));
    }

    [Fact]
    public void AssertHasNonceInCspPassesForReportOnlyHeader()
    {
        using var response = CreateResponse("Content-Security-Policy-Report-Only", "script-src 'nonce-xyz'");

        Assert.Null(Record.Exception(response.AssertHasNonceInCsp));
    }

    [Fact]
    public void AssertHasNonceInCspFailsWithoutCspHeader()
    {
        using var response = CreateResponse();

        var exception = Record.Exception(response.AssertHasNonceInCsp);

        Assert.NotNull(exception);
        Assert.Contains("CSP header", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AssertHasNonceInCspFailsWithoutNonce()
    {
        using var response = CreateResponse("Content-Security-Policy", "default-src 'self'");

        Assert.NotNull(Record.Exception(response.AssertHasNonceInCsp));
    }

    [Fact]
    public void AssertHasNoNonceInCspPassesWhenHeaderIsMissing()
    {
        using var response = CreateResponse();

        Assert.Null(Record.Exception(response.AssertHasNoNonceInCsp));
    }

    [Fact]
    public void AssertHasNoNonceInCspPassesWhenNonceIsAbsent()
    {
        using var response = CreateResponse("Content-Security-Policy", "default-src 'self'");

        Assert.Null(Record.Exception(response.AssertHasNoNonceInCsp));
    }

    [Fact]
    public void AssertHasNoNonceInCspFailsWhenNonceIsPresent()
    {
        using var response = CreateResponse("Content-Security-Policy", "script-src 'nonce-abc'");

        Assert.NotNull(Record.Exception(response.AssertHasNoNonceInCsp));
    }

    [Fact]
    public void AssertHasNonceInCspPrefersTheEnforceHeader()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.TryAddWithoutValidation("Content-Security-Policy", "script-src 'nonce-abc'");
        response.Headers.TryAddWithoutValidation("Content-Security-Policy-Report-Only", "script-src 'self'");

        Assert.Null(Record.Exception(response.AssertHasNonceInCsp));
    }

    [Theory]
    [InlineData("Content-Security-Policy")]
    [InlineData("Content-Security-Policy-Report-Only")]
    public void NonceTokenIsNotAssembledAcrossSeparateHeaderValues(string headerName)
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        string[] values = ["script-src 'nonce", "-abc'"];
        response.Headers.TryAddWithoutValidation(headerName, values);

        // The two header values are space-joined, so a nonce token cannot be spliced together across them.
        Assert.Null(Record.Exception(response.AssertHasNoNonceInCsp));
        Assert.NotNull(Record.Exception(response.AssertHasNonceInCsp));
    }

    [Fact]
    public void AssertHasNonceInCspRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => CspNonceAssertions.AssertHasNonceInCsp(null!));
    }

    [Fact]
    public void AssertHasNoNonceInCspRejectsNullResponse()
    {
        Assert.Throws<ArgumentNullException>(() => CspNonceAssertions.AssertHasNoNonceInCsp(null!));
    }

    private static HttpResponseMessage CreateResponse(string? headerName = null, string? value = null)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        if (headerName is not null)
        {
            response.Headers.TryAddWithoutValidation(headerName, value);
        }

        return response;
    }
}
