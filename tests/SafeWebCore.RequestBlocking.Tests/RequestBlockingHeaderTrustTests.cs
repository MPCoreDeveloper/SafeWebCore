using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// Header-based country and client-IP resolution must only be believed when the request comes from a
/// configured proxy range — otherwise a client could spoof its way past every rule.
/// </summary>
public sealed class RequestBlockingHeaderTrustTests
{
    [Fact]
    public async Task CountryHeaderIsUsedWhenTheProxyIsTrusted()
    {
        var options = new RequestBlockingOptions
        {
            CountryHeaderName = "CF-IPCountry",
            TrustedProxyIpRanges = ["10.0.0.0/8"]
        };
        options.AllowOnlyNetherlands();

        var context = MiddlewareTestHost.CreateContext("10.1.2.3");
        context.Request.Headers["CF-IPCountry"] = "US";
        var next = new RecordingNext();

        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver(null))
            .InvokeAsync(context);

        Assert.False(next.WasCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Fact]
    public async Task CountryHeaderIsIgnoredWhenTheClientIsNotATrustedProxy()
    {
        var options = new RequestBlockingOptions
        {
            CountryHeaderName = "CF-IPCountry",
            TrustedProxyIpRanges = ["10.0.0.0/8"]
        };
        options.AllowOnlyNetherlands();

        var context = MiddlewareTestHost.CreateContext("203.0.113.7");
        context.Request.Headers["CF-IPCountry"] = "NL";
        var next = new RecordingNext();

        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("US"))
            .InvokeAsync(context);

        Assert.False(next.WasCalled);
    }

    [Fact]
    public async Task ClientIpHeaderIsUsedWhenTheProxyIsTrusted()
    {
        var options = new RequestBlockingOptions
        {
            ClientIpHeaderName = "CF-Connecting-IP",
            TrustedProxyIpRanges = ["10.0.0.0/8"]
        };
        options.BlockIpRanges("203.0.113.0/24");

        var context = MiddlewareTestHost.CreateContext("10.1.2.3");
        context.Request.Headers["CF-Connecting-IP"] = "203.0.113.7";
        var next = new RecordingNext();

        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.False(next.WasCalled);
    }

    [Fact]
    public async Task ClientIpHeaderIsIgnoredWhenTheClientIsNotATrustedProxy()
    {
        var options = new RequestBlockingOptions
        {
            ClientIpHeaderName = "CF-Connecting-IP",
            TrustedProxyIpRanges = ["10.0.0.0/8"]
        };
        options.BlockIpRanges("203.0.113.0/24");

        var context = MiddlewareTestHost.CreateContext("198.51.100.9");
        context.Request.Headers["CF-Connecting-IP"] = "203.0.113.7";
        var next = new RecordingNext();

        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.True(next.WasCalled);
    }

    [Fact]
    public async Task FirstForwardedForEntryIsUsed()
    {
        var options = new RequestBlockingOptions
        {
            ClientIpHeaderName = "X-Forwarded-For",
            TrustedProxyIpRanges = ["10.0.0.0/8"]
        };
        options.BlockIpRanges("203.0.113.0/24");

        var context = MiddlewareTestHost.CreateContext("10.1.2.3");
        context.Request.Headers["X-Forwarded-For"] = "203.0.113.7, 10.1.2.3";
        var next = new RecordingNext();

        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.False(next.WasCalled);
    }

    [Fact]
    public async Task UnparsableClientIpHeaderFallsBackToTheRemoteAddress()
    {
        var options = new RequestBlockingOptions
        {
            ClientIpHeaderName = "CF-Connecting-IP",
            TrustedProxyIpRanges = ["10.0.0.0/8"]
        };
        options.BlockIpRanges("203.0.113.0/24");

        var context = MiddlewareTestHost.CreateContext("10.1.2.3");
        context.Request.Headers["CF-Connecting-IP"] = "not-an-address";
        var next = new RecordingNext();

        await MiddlewareTestHost.CreateMiddleware(options, next.Delegate).InvokeAsync(context);

        Assert.True(next.WasCalled);
    }

    [Fact]
    public async Task AllowListBypassAppliesToTheForwardedAddress()
    {
        var options = new RequestBlockingOptions
        {
            ClientIpHeaderName = "CF-Connecting-IP",
            TrustedProxyIpRanges = ["10.0.0.0/8"]
        };
        options.AllowOnlyNetherlands();
        options.AllowIpAddresses("203.0.113.7");

        var context = MiddlewareTestHost.CreateContext("10.1.2.3");
        context.Request.Headers["CF-Connecting-IP"] = "203.0.113.7";
        var next = new RecordingNext();

        await MiddlewareTestHost
            .CreateMiddleware(options, next.Delegate, countryResolver: new StubCountryResolver("US"))
            .InvokeAsync(context);

        Assert.True(next.WasCalled);
    }
}
