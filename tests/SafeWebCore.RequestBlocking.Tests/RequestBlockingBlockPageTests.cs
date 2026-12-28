using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// A blocked browser can receive a page while an API call receives only the status code: the response shape
/// follows the client, not one global setting.
/// </summary>
public sealed class RequestBlockingBlockPageTests
{
    private const string BrowserAccept = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";

    [Fact]
    public async Task BrowserReceivesTheBuiltInPage()
    {
        var context = CreateBrowserContext();
        var next = new RecordingNext();

        await CreateMiddleware(Blocked(new RequestBlockingOptions { UseHtmlPageForBrowsers = true }), next)
            .InvokeAsync(context);

        var body = await MiddlewareTestHost.ReadResponseBodyAsync(context);

        Assert.False(next.WasCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.StartsWith("text/html", context.Response.ContentType, StringComparison.Ordinal);
        Assert.Contains("<html", body, StringComparison.Ordinal);
        Assert.Contains("Access denied", body, StringComparison.Ordinal);
        Assert.Equal("no-store", context.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task ApiClientReceivesOnlyTheStatusCode()
    {
        var context = CreateApiContext(accept: "application/json");
        var next = new RecordingNext();

        await CreateMiddleware(Blocked(new RequestBlockingOptions { UseHtmlPageForBrowsers = true }), next)
            .InvokeAsync(context);

        Assert.False(next.WasCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Null(context.Response.ContentType);
        Assert.Equal(0, context.Response.Body.Length);
        Assert.Equal(0, context.Response.ContentLength);
    }

    [Fact]
    public async Task ClientWithoutAnAcceptHeaderIsTreatedAsAMachine()
    {
        var context = CreateApiContext(accept: null);

        await CreateMiddleware(Blocked(new RequestBlockingOptions { UseHtmlPageForBrowsers = true }), new RecordingNext())
            .InvokeAsync(context);

        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task HtmlPageIsNotServedWhenTheOptionIsOff()
    {
        var context = CreateBrowserContext();
        var options = Blocked(new RequestBlockingOptions { HtmlPageBody = "<p>never served</p>" });

        await CreateMiddleware(options, new RecordingNext()).InvokeAsync(context);

        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task CustomPageIsRenderedWithEncodedPlaceholders()
    {
        var options = new RequestBlockingOptions
        {
            UseHtmlPageForBrowsers = true,
            HtmlPageBody = "<p>{reason}|{statusCode}|{requestId}|{country}|{ipAddress}|{path}</p>"
        };
        options.BlockCountries("US");

        var context = CreateBrowserContext(path: "/x/<script>alert(1)</script>");
        context.TraceIdentifier = "req-42";

        await CreateMiddleware(options, new RecordingNext(), country: "US").InvokeAsync(context);

        var body = await MiddlewareTestHost.ReadResponseBodyAsync(context);

        Assert.Contains("Country|403|req-42|US|203.0.113.7|", body, StringComparison.Ordinal);
        Assert.Contains("/x/&lt;script&gt;alert(1)&lt;/script&gt;", body, StringComparison.Ordinal);
        Assert.DoesNotContain("<script>alert", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HtmlContentTypeOverrideIsUsed()
    {
        var options = Blocked(new RequestBlockingOptions
        {
            UseHtmlPageForBrowsers = true,
            HtmlContentType = "text/html; charset=utf-8; profile=\"blocked\""
        });

        var context = CreateBrowserContext();
        await CreateMiddleware(options, new RecordingNext()).InvokeAsync(context);

        Assert.Equal("text/html; charset=utf-8; profile=\"blocked\"", context.Response.ContentType);
    }

    [Fact]
    public async Task FetchMetadataCorsCountsAsAMachine()
    {
        var context = CreateBrowserContext();
        context.Request.Headers["Sec-Fetch-Mode"] = "cors";

        await CreateMiddleware(Blocked(new RequestBlockingOptions { UseHtmlPageForBrowsers = true }), new RecordingNext())
            .InvokeAsync(context);

        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task FetchMetadataNavigateCountsAsABrowser()
    {
        var context = CreateBrowserContext();
        context.Request.Headers["Sec-Fetch-Mode"] = "navigate";

        await CreateMiddleware(Blocked(new RequestBlockingOptions { UseHtmlPageForBrowsers = true }), new RecordingNext())
            .InvokeAsync(context);

        Assert.NotEqual(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task XmlHttpRequestCountsAsAMachine()
    {
        var context = CreateBrowserContext();
        context.Request.Headers.XRequestedWith = "XMLHttpRequest";

        await CreateMiddleware(Blocked(new RequestBlockingOptions { UseHtmlPageForBrowsers = true }), new RecordingNext())
            .InvokeAsync(context);

        Assert.Equal(0, context.Response.Body.Length);
    }

    [Fact]
    public async Task PlainTextBodyIsUsedForMachinesWhileBrowsersGetThePage()
    {
        var options = Blocked(new RequestBlockingOptions
        {
            UseHtmlPageForBrowsers = true,
            ResponseBody = "Blocked by policy ({reason})."
        });

        var machine = CreateApiContext(accept: "application/json");
        await CreateMiddleware(options, new RecordingNext()).InvokeAsync(machine);

        Assert.Equal("Blocked by policy (IpAddress).", await MiddlewareTestHost.ReadResponseBodyAsync(machine));
        Assert.Equal("text/plain; charset=utf-8", machine.Response.ContentType);

        var browser = CreateBrowserContext();
        await CreateMiddleware(options, new RecordingNext()).InvokeAsync(browser);

        var html = await MiddlewareTestHost.ReadResponseBodyAsync(browser);
        Assert.Contains("<html", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EventRecordsWhetherTheClientWasABrowser()
    {
        var sink = new CapturingSink();
        var options = Blocked(new RequestBlockingOptions { UseHtmlPageForBrowsers = true });

        await CreateMiddleware(options, new RecordingNext(), sinks: [sink]).InvokeAsync(CreateBrowserContext());
        Assert.True(Assert.Single(sink.Events).IsBrowserRequest);

        sink.Events.Clear();
        await CreateMiddleware(options, new RecordingNext(), sinks: [sink])
            .InvokeAsync(CreateApiContext(accept: "application/json"));
        Assert.False(Assert.Single(sink.Events).IsBrowserRequest);
    }

    private static RequestBlockingOptions Blocked(RequestBlockingOptions options)
    {
        options.BlockIpAddresses("203.0.113.7");
        return options;
    }

    private static HttpContext CreateBrowserContext(string path = "/")
    {
        var context = MiddlewareTestHost.CreateContext(path: path);
        context.Request.Headers.Accept = BrowserAccept;
        return context;
    }

    private static HttpContext CreateApiContext(string? accept)
    {
        var context = MiddlewareTestHost.CreateContext();
        if (accept is not null)
        {
            context.Request.Headers.Accept = accept;
        }

        return context;
    }

    private static Middleware.RequestBlockingMiddleware CreateMiddleware(
        RequestBlockingOptions options,
        RecordingNext next,
        string? country = null,
        IBlockedRequestSink[]? sinks = null)
        => MiddlewareTestHost.CreateMiddleware(
            options,
            next.Delegate,
            countryResolver: new StubCountryResolver(country),
            sinks: sinks);
}
