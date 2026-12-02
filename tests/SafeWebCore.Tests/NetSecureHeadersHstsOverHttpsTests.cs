using Microsoft.AspNetCore.Http;
using SafeWebCore.Abstractions;
using SafeWebCore.Infrastructure;
using SafeWebCore.Middleware;
using SafeWebCore.Options;
using ExtOptions = Microsoft.Extensions.Options.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Tests for the opt-in <see cref="NetSecureHeadersOptions.EmitHstsOnlyOverHttps"/> switch.
/// </summary>
public sealed class NetSecureHeadersHstsOverHttpsTests
{
    [Fact]
    public async Task HstsIsEmittedOnHttpByDefault()
    {
        var context = CreateContext("http");

        await CreateMiddleware(new NetSecureHeadersOptions()).InvokeAsync(context, _ => Task.CompletedTask);

        Assert.True(context.Response.Headers.ContainsKey(HeaderNames.StrictTransportSecurity));
    }

    [Fact]
    public async Task HstsIsSkippedOnHttpWhenHttpsOnlyIsEnabled()
    {
        var context = CreateContext("http");

        await CreateMiddleware(new NetSecureHeadersOptions { EmitHstsOnlyOverHttps = true })
            .InvokeAsync(context, _ => Task.CompletedTask);

        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.StrictTransportSecurity));
    }

    [Fact]
    public async Task HstsIsEmittedOnHttpsWhenHttpsOnlyIsEnabled()
    {
        var context = CreateContext("https");

        await CreateMiddleware(new NetSecureHeadersOptions { EmitHstsOnlyOverHttps = true })
            .InvokeAsync(context, _ => Task.CompletedTask);

        Assert.True(context.Response.Headers.ContainsKey(HeaderNames.StrictTransportSecurity));
    }

    [Fact]
    public async Task HstsIsNeverEmittedWhenDisabled()
    {
        var context = CreateContext("https");

        await CreateMiddleware(new NetSecureHeadersOptions { EnableHsts = false })
            .InvokeAsync(context, _ => Task.CompletedTask);

        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.StrictTransportSecurity));
    }

    [Fact]
    public void CloneCopiesTheHttpsOnlyFlag()
    {
        var options = new NetSecureHeadersOptions { EmitHstsOnlyOverHttps = true };

        Assert.True(options.Clone().EmitHstsOnlyOverHttps);
    }

    private static DefaultHttpContext CreateContext(string scheme)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        return context;
    }

    private static NetSecureHeadersMiddleware CreateMiddleware(NetSecureHeadersOptions options)
        => new(new StubNonceService(), ExtOptions.Create(options), new SecurityEventDispatcher([]));

    private sealed class StubNonceService : INonceService
    {
        public string GenerateNonce() => "test-nonce";
    }
}
