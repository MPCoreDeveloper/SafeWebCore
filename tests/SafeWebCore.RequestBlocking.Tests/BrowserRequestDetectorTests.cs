using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Infrastructure;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// The browser-vs-machine decision that drives the response shape.
/// </summary>
public sealed class BrowserRequestDetectorTests
{
    [Theory]
    [InlineData("text/html,application/xhtml+xml", true)]
    [InlineData("text/html;q=0.9", true)]
    [InlineData("TEXT/HTML", true)]
    [InlineData("application/json", false)]
    [InlineData("text/plain", false)]
    [InlineData("*/*", false)]
    public void AcceptHeaderDecides(string accept, bool expected)
        => Assert.Equal(expected, BrowserRequestDetector.IsBrowserRequest(CreateContext(accept)));

    [Fact]
    public void MissingAcceptHeaderIsAMachine()
        => Assert.False(BrowserRequestDetector.IsBrowserRequest(CreateContext(null)));

    [Theory]
    [InlineData("navigate", true)]
    [InlineData("NAVIGATE", true)]
    [InlineData("cors", false)]
    [InlineData("no-cors", false)]
    [InlineData("same-origin", false)]
    public void FetchMetadataOverridesTheAcceptHeader(string mode, bool expected)
    {
        var context = CreateContext("text/html");
        context.Request.Headers["Sec-Fetch-Mode"] = mode;

        Assert.Equal(expected, BrowserRequestDetector.IsBrowserRequest(context));
    }

    [Fact]
    public void XmlHttpRequestIsAMachine()
    {
        var context = CreateContext("text/html");
        context.Request.Headers.XRequestedWith = "XMLHttpRequest";

        Assert.False(BrowserRequestDetector.IsBrowserRequest(context));
    }

    private static DefaultHttpContext CreateContext(string? accept)
    {
        var context = new DefaultHttpContext();
        if (accept is not null)
        {
            context.Request.Headers.Accept = accept;
        }

        return context;
    }
}
