using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Attributes;
using SafeWebCore.RequestBlocking.Middleware;
using SafeWebCore.RequestBlocking.Models;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// End-to-end decisions of the middleware (no server needed): country, IP, range, user agent, path,
/// exclusions and the response shape.
/// </summary>
public sealed class RequestBlockingMiddlewareDecisionTests
{
    [Fact]
    public async Task BlocksCountryOutsideTheAllowList()
    {
        var options = new RequestBlockingOptions();
        options.AllowOnlyNetherlands();

        var context = MiddlewareTestHost.CreateContext();
        var next = new RecordingNext();
        var middleware = MiddlewareTestHost.CreateMiddleware(
            options, next.Delegate, countryResolver: new StubCountryResolver("US"));

        await middleware.InvokeAsync(context);

        Assert.False(next.WasCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task AllowsCountryInsideTheAllowList()
    {
        var options = new RequestBlockingOptions();
        options.AllowOnlyBenelux();

        var context = MiddlewareTestHost.CreateContext();
        var next = new RecordingNext();
        var middleware = MiddlewareTestHost.CreateMiddleware(
            options, next.Delegate, countryResolver: new StubCountryResolver("be"));

        await middleware.InvokeAsync(context);

        Assert.True(next.WasCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Fact]
    public async Task UnknownCountryIsAllowedByDefault()
    {
        var options = new RequestBlockingOptions();
        options.AllowOnlyNetherlands();

        var context = MiddlewareTestHost.CreateContext();
        var next = new RecordingNext();
        var middleware = MiddlewareTestHost.CreateMiddleware(
            options, next.Delegate, countryResolver: new StubCountryResolver(null));

        await middleware.InvokeAsync(context);

        Assert.True(next.WasCalled);
    }

    [Fact]
    public async Task UnknownCountryIsBlockedWhenConfigured()
    {
        var options = new RequestBlockingOptions { BlockUnknownCountry = true };
        options.AllowOnlyNetherlands();

        var context = MiddlewareTestHost.CreateContext();
        var next = new RecordingNext();
        var middleware = MiddlewareTestHost.CreateMiddleware(
            options, next.Delegate, countryResolver: new StubCountryResolver(null));

        await middleware.InvokeAsync(context);

        Assert.False(next.WasCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task BlocksListedCountryWhileOthersPass()
    {
        var options = new RequestBlockingOptions();
        options.BlockCountries("US");

        var blockedContext = MiddlewareTestHost.CreateContext();
        var blockedNext = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, blockedNext.Delegate, countryResolver: new StubCountryResolver("US"))
            .InvokeAsync(blockedContext);

        var allowedContext = MiddlewareTestHost.CreateContext();
        var allowedNext = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, allowedNext.Delegate, countryResolver: new StubCountryResolver("NL"))
            .InvokeAsync(allowedContext);

        Assert.False(blockedNext.WasCalled);
        Assert.True(allowedNext.WasCalled);
    }

    [Fact]
    public async Task BlocksExactIpAddress()
    {
        var options = new RequestBlockingOptions();
        options.BlockIpAddresses("203.0.113.7");

        var context = MiddlewareTestHost.CreateContext("203.0.113.7");
        var next = new RecordingNext();
        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.False(next.WasCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task BlocksIpRangeAndReportsTheReason()
    {
        var options = new RequestBlockingOptions { EmitBlockReasonHeader = true };
        options.BlockIpRanges("203.0.113.0/24");

        var context = MiddlewareTestHost.CreateContext("203.0.113.99");
        var next = new RecordingNext();
        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.False(next.WasCalled);
        Assert.Equal(
            BlockReason.IpRange.ToString(),
            context.Response.Headers[RequestBlockingMiddleware.BlockedReasonHeaderName].ToString());
    }

    [Theory]
    [InlineData("203.0.113.7", true)]
    [InlineData("203.0.114.7", false)]
    public async Task IpRangeMatchingRespectsItsBoundaries(string address, bool blocked)
    {
        var options = new RequestBlockingOptions();
        options.BlockIpRanges("203.0.113.0/24");

        var context = MiddlewareTestHost.CreateContext(address);
        var next = new RecordingNext();
        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.Equal(blocked, !next.WasCalled);
    }

    [Fact]
    public async Task BlocksIpv6Range()
    {
        var options = new RequestBlockingOptions();
        options.BlockIpRanges("2001:db8::/32");

        var context = MiddlewareTestHost.CreateContext("2001:db8:1234::1");
        var next = new RecordingNext();
        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.False(next.WasCalled);
    }

    [Fact]
    public async Task AllowedIpAddressBypassesEveryOtherRule()
    {
        var options = new RequestBlockingOptions();
        options.AllowOnlyNetherlands();
        options.AllowIpAddresses("203.0.113.7");

        var context = MiddlewareTestHost.CreateContext("203.0.113.7");
        var next = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("US"))
            .InvokeAsync(context);

        Assert.True(next.WasCalled);
    }

    [Fact]
    public async Task BlocksUserAgentToken()
    {
        var options = new RequestBlockingOptions();
        options.BlockUserAgentTokens("sqlmap", "nikto");

        var context = MiddlewareTestHost.CreateContext(userAgent: "Mozilla/5.0 sqlmap/1.7");
        var next = new RecordingNext();
        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.False(next.WasCalled);
    }

    [Theory]
    [InlineData("/wp-admin", "/wp-admin*", false)]
    [InlineData("/wp-admin/setup.php", "/wp-admin*", false)]
    [InlineData("/wp-login.php", "*.php", false)]
    [InlineData("/products/1", "*.php", true)]
    public async Task BlockedPathPatternsUseWildcards(string path, string pattern, bool passes)
    {
        var options = new RequestBlockingOptions();
        options.BlockPaths(pattern);

        var context = MiddlewareTestHost.CreateContext(path: path);
        var next = new RecordingNext();
        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.Equal(passes, next.WasCalled);
    }

    [Fact]
    public async Task ExcludedPathIsNeverBlocked()
    {
        var options = new RequestBlockingOptions();
        options.ExcludePaths("/health");
        options.BlockCountries("US");

        var context = MiddlewareTestHost.CreateContext(path: "/health/live");
        var next = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("US"))
            .InvokeAsync(context);

        Assert.True(next.WasCalled);
    }

    [Fact]
    public async Task EndpointWithSkipAttributeIsExempt()
    {
        var options = new RequestBlockingOptions();
        options.BlockCountries("US");

        var context = MiddlewareTestHost.CreateContext();
        context.SetEndpoint(new Endpoint(
            null,
            new EndpointMetadataCollection(new SkipRequestBlockingAttribute()),
            "webhook"));

        var next = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("US"))
            .InvokeAsync(context);

        Assert.True(next.WasCalled);
    }

    [Fact]
    public async Task DisabledOptionsPassEverythingThrough()
    {
        var options = new RequestBlockingOptions { Enabled = false };
        options.BlockCountries("US");

        var context = MiddlewareTestHost.CreateContext();
        var next = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("US"))
            .InvokeAsync(context);

        Assert.True(next.WasCalled);
    }

    [Fact]
    public async Task CustomStatusAndBodyAreWrittenForABlockedRequest()
    {
        var options = new RequestBlockingOptions
        {
            StatusCode = StatusCodes.Status451UnavailableForLegalReasons,
            ResponseBody = "Blocked by policy."
        };
        options.BlockCountries("US");

        var context = MiddlewareTestHost.CreateContext();
        var next = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("US"))
            .InvokeAsync(context);

        Assert.Equal(StatusCodes.Status451UnavailableForLegalReasons, context.Response.StatusCode);
        Assert.Equal("text/plain; charset=utf-8", context.Response.ContentType);
        Assert.Equal("Blocked by policy.", await ReadBodyAsync(context));
    }

    [Fact]
    public async Task AllowedRequestIsNotModified()
    {
        var options = new RequestBlockingOptions();
        options.AllowOnlyNetherlands();

        var context = MiddlewareTestHost.CreateContext(path: "/api/products");
        var next = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("NL"))
            .InvokeAsync(context);

        Assert.True(next.WasCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Empty(context.Response.Headers);
    }

    [Fact]
    public async Task BlockedRequestIsDispatchedToSinksWithItsMetadata()
    {
        var options = new RequestBlockingOptions();
        options.BlockCountries("US");

        var sink = new CapturingSink();
        var context = MiddlewareTestHost.CreateContext(path: "/login", method: "POST", userAgent: "curl/8");
        await MiddlewareTestHost
            .CreateMiddleware(
                options,
                new RecordingNext().Delegate,
                countryResolver: new StubCountryResolver("US"),
                sinks: [sink])
            .InvokeAsync(context);

        var blockedRequest = Assert.Single(sink.Events);
        Assert.Equal(BlockReason.Country, blockedRequest.Reason);
        Assert.Equal("203.0.113.7", blockedRequest.IpAddress);
        Assert.Equal("/login", blockedRequest.Path);
        Assert.Equal("POST", blockedRequest.Method);
        Assert.Equal("US", blockedRequest.CountryCode);
        Assert.Equal("curl/8", blockedRequest.UserAgent);
        Assert.NotEqual(default, blockedRequest.Timestamp);
    }

    [Fact]
    public async Task LoggingCanBeDisabledWithoutAffectingTheDecision()
    {
        var options = new RequestBlockingOptions { LogBlockedRequests = false };
        options.BlockCountries("US");

        var sink = new CapturingSink();
        var context = MiddlewareTestHost.CreateContext();
        var next = new RecordingNext();
        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("US"), sinks: [sink])
            .InvokeAsync(context);

        Assert.False(next.WasCalled);
        Assert.Empty(sink.Events);
    }

    [Fact]
    public async Task MissingRemoteIpAddressStillAppliesTheOtherRules()
    {
        var options = new RequestBlockingOptions();
        options.BlockUserAgentTokens("scanner");

        var context = MiddlewareTestHost.CreateContext(userAgent: "scanner/1.0");
        context.Connection.RemoteIpAddress = null;
        var next = new RecordingNext();
        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.False(next.WasCalled);
    }

    [Fact]
    public async Task MappedIpv4AddressMatchesAnIpv4Rule()
    {
        var options = new RequestBlockingOptions();
        options.BlockIpAddresses("203.0.113.7");

        var context = MiddlewareTestHost.CreateContext("::ffff:203.0.113.7");
        var next = new RecordingNext();
        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.False(next.WasCalled);
    }

    private static async Task<string> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        return await reader.ReadToEndAsync();
    }
}

