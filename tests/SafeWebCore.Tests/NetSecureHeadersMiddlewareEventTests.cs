using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SafeWebCore.Abstractions;
using SafeWebCore.Extensions;
using SafeWebCore.Infrastructure;
using SafeWebCore.Options;

using ExtOptions = Microsoft.Extensions.Options.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Tests for the telemetry events the middleware emits, and the metrics-less constructor.
/// </summary>
public sealed class NetSecureHeadersMiddlewareEventTests
{
    [Fact]
    public async Task HeadersAppliedEventCarriesItsProperties()
    {
        var sink = new RecordingSecurityEventSink();
        using var host = await CreateHostAsync(_ => { }, services => services.AddSingleton<ISecurityEventSink>(sink));
        using var client = host.GetTestClient();

        await client.GetAsync("/", TestContext.Current.CancellationToken);

        var applied = sink.Events.FirstOrDefault(e => e.EventType == SecurityEventType.HeadersApplied);
        Assert.NotNull(applied);
        Assert.True((bool)applied.Properties["HasCsp"]!);
        Assert.False((bool)applied.Properties["UseReportOnly"]!);
        Assert.Null(applied.Properties["MatchedPathPolicy"]);

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task PathPolicyMatchEmitsAnEvent()
    {
        var sink = new RecordingSecurityEventSink();
        using var host = await CreateHostAsync(
            options => options.PathPolicy("/api", api => api.ReferrerPolicyValue = "no-referrer"),
            services => services.AddSingleton<ISecurityEventSink>(sink));
        using var client = host.GetTestClient();

        var response = await client.GetAsync("/api/ping", TestContext.Current.CancellationToken);

        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").First());

        var matched = sink.Events.FirstOrDefault(e => e.EventType == SecurityEventType.PathPolicyMatched);
        Assert.NotNull(matched);
        Assert.Equal("/api", matched.Properties["MatchedPathPolicy"]);

        await host.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ThreeArgumentConstructorWithoutMetricsDoesNotThrow()
    {
        var middleware = new SafeWebCore.Middleware.NetSecureHeadersMiddleware(
            new NonceService(),
            ExtOptions.Create(new NetSecureHeadersOptions()),
            new SecurityEventDispatcher([]));

        var context = new DefaultHttpContext();

        var exception = await Record.ExceptionAsync(() => middleware.InvokeAsync(context, _ => Task.CompletedTask));

        Assert.Null(exception);
    }

    private static Task<IHost> CreateHostAsync(
        Action<NetSecureHeadersOptions> configure,
        Action<IServiceCollection>? configureServices = null)
        => new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddNetSecureHeaders(configure);
                    configureServices?.Invoke(services);
                });
                webBuilder.Configure(app =>
                {
                    app.UseNetSecureHeaders();
                    app.UseRouting();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapGet("/api/ping", () => "pong");
                        endpoints.MapGet("/", () => "ok");
                    });
                });
            })
            .StartAsync(TestContext.Current.CancellationToken);

    private sealed class RecordingSecurityEventSink : ISecurityEventSink
    {
        public List<SecurityEvent> Events { get; } = [];

        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(securityEvent);
            return Task.CompletedTask;
        }
    }
}
