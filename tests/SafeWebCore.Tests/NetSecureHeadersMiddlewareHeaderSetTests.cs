using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SafeWebCore.Extensions;
using SafeWebCore.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins the exact header set the middleware emits, the NEL header and the server/X-Powered-By removal variants.
/// </summary>
public sealed class NetSecureHeadersMiddlewareHeaderSetTests
{
    private static async Task<IHost> CreateHostAsync(
        Action<NetSecureHeadersOptions> configure,
        bool addLeakyHeaders = false)
    {
        return await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddNetSecureHeaders(configure);
                });
                webBuilder.Configure(app =>
                {
                    app.UseNetSecureHeaders();
                    if (addLeakyHeaders)
                    {
                        app.Use(async (context, next) =>
                        {
                            context.Response.Headers["Server"] = "leaky-server";
                            context.Response.Headers["X-Powered-By"] = "ASP.NET";
                            await next();
                        });
                    }

                    app.UseRouting();
                    app.UseEndpoints(endpoints => endpoints.MapGet("/", () => "ok"));
                });
            })
            .StartAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task DefaultRequestEmitsTheCompleteHeaderSetExactly()
    {
        using var host = await CreateHostAsync(_ => { });
        using var client = host.GetTestClient();

        var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal("max-age=31536000; includeSubDomains; preload", response.Headers.GetValues("Strict-Transport-Security").First());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").First());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").First());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").First());
        Assert.Equal("camera=(), microphone=(), geolocation=()", response.Headers.GetValues("Permissions-Policy").First());
        Assert.Equal("require-corp", response.Headers.GetValues("Cross-Origin-Embedder-Policy").First());
        Assert.Equal("same-origin", response.Headers.GetValues("Cross-Origin-Opener-Policy").First());
        Assert.Equal("same-origin", response.Headers.GetValues("Cross-Origin-Resource-Policy").First());
        Assert.Equal("off", response.Headers.GetValues("X-DNS-Prefetch-Control").First());
        Assert.Equal("none", response.Headers.GetValues("X-Permitted-Cross-Domain-Policies").First());
        Assert.True(response.Headers.Contains("Content-Security-Policy"));

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task NelHeaderIsEmittedWhenEnabled()
    {
        const string nelValue = "{\"report_to\":\"default\",\"max_age\":2592000}";
        using var host = await CreateHostAsync(options =>
        {
            options.EnableNel = true;
            options.NelValue = nelValue;
        });
        using var client = host.GetTestClient();

        var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal(nelValue, response.Headers.GetValues("NEL").First());

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ServerIsRemovedButXPoweredByIsKeptByDefault()
    {
        using var host = await CreateHostAsync(_ => { }, addLeakyHeaders: true);
        using var client = host.GetTestClient();

        var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Server"));
        Assert.Equal("ASP.NET", response.Headers.GetValues("X-Powered-By").First());

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task XPoweredByIsRemovedWhenEnabledButServerIsKept()
    {
        using var host = await CreateHostAsync(
            options =>
            {
                options.RemoveServerHeader = false;
                options.RemoveXPoweredBy = true;
            },
            addLeakyHeaders: true);
        using var client = host.GetTestClient();

        var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal("leaky-server", response.Headers.GetValues("Server").First());
        Assert.False(response.Headers.Contains("X-Powered-By"));

        await host.StopAsync(TestContext.Current.CancellationToken);
    }
}
