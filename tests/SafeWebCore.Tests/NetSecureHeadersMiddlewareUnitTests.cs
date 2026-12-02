using System.Diagnostics.Metrics;
using Microsoft.AspNetCore.Http;
using SafeWebCore.Abstractions;
using SafeWebCore.Attributes;
using SafeWebCore.Infrastructure;
using SafeWebCore.Metadata;
using SafeWebCore.Middleware;
using SafeWebCore.Options;
using ExtOptions = Microsoft.Extensions.Options.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Direct <see cref="NetSecureHeadersMiddleware.InvokeAsync"/> tests pinning the constructor and invoke guards,
/// the skip attribute, the CSP/NEL gates, the metrics counters, the telemetry event and custom policies.
/// </summary>
public sealed class NetSecureHeadersMiddlewareUnitTests
{
    [Fact]
    public void ConstructorRejectsNullNonceService()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new NetSecureHeadersMiddleware(null!, ExtOptions.Create(new NetSecureHeadersOptions()), EmptyDispatcher()));
    }

    [Fact]
    public void ConstructorRejectsNullOptions()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new NetSecureHeadersMiddleware(new StubNonceService(), null!, EmptyDispatcher()));
    }

    [Fact]
    public void ConstructorRejectsNullEventDispatcher()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new NetSecureHeadersMiddleware(new StubNonceService(), ExtOptions.Create(new NetSecureHeadersOptions()), null!));
    }

    [Fact]
    public async Task InvokeRejectsNullContext()
    {
        var middleware = CreateMiddleware(new NetSecureHeadersOptions());

        await Assert.ThrowsAsync<ArgumentNullException>(() => middleware.InvokeAsync(null!, _ => Task.CompletedTask));
    }

    [Fact]
    public async Task InvokeRejectsNullNext()
    {
        var middleware = CreateMiddleware(new NetSecureHeadersOptions());

        await Assert.ThrowsAsync<ArgumentNullException>(() => middleware.InvokeAsync(new DefaultHttpContext(), null!));
    }

    [Fact]
    public async Task SkipAttributeBypassesHeaderApplication()
    {
        var middleware = CreateMiddleware(new NetSecureHeadersOptions());
        var context = new DefaultHttpContext();
        context.SetEndpoint(new Endpoint(
            requestDelegate: null,
            new EndpointMetadataCollection(new SkipNetSecureHeadersAttribute()),
            displayName: "skip"));
        var nextCalled = false;

        await middleware.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.XContentTypeOptions));
        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.ContentSecurityPolicy));
    }

    [Fact]
    public async Task CspDisabledOmitsCspHeader()
    {
        var options = new NetSecureHeadersOptions { EnableCsp = false };
        var middleware = CreateMiddleware(options);
        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.ContentSecurityPolicy));
        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.ContentSecurityPolicyReportOnly));
    }

    [Fact]
    public async Task NelOmittedWhenDisabledEvenWithValue()
    {
        var options = new NetSecureHeadersOptions { EnableNel = false, NelValue = """{"report_to":"default"}""" };
        var middleware = CreateMiddleware(options);
        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.NetworkErrorLogging));
    }

    [Fact]
    public async Task NelEmittedWhenEnabledWithValue()
    {
        var options = new NetSecureHeadersOptions { EnableNel = true, NelValue = """{"report_to":"default"}""" };
        var middleware = CreateMiddleware(options);
        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal("""{"report_to":"default"}""", context.Response.Headers[HeaderNames.NetworkErrorLogging].ToString());
    }

    [Fact]
    public async Task HeadersAppliedCounterIncrementsOnTheProvidedMetricsInstance()
    {
        var metrics = new SafeWebCoreMetrics();
        var middleware = CreateMiddleware(new NetSecureHeadersOptions(), metrics: metrics);

        long total = 0;
        using var listener = new MeterListener();
        listener.SetMeasurementEventCallback<long>((instrument, measurement, _, _) =>
        {
            if (ReferenceEquals(instrument, metrics.HeadersApplied))
            {
                Interlocked.Add(ref total, measurement);
            }
        });
        listener.EnableMeasurementEvents(metrics.HeadersApplied);
        listener.Start();

        await middleware.InvokeAsync(new DefaultHttpContext(), _ => Task.CompletedTask);

        Assert.Equal(1, Interlocked.Read(ref total));
    }

    [Fact]
    public async Task PathPolicyMatchIncrementsTheMatchCounter()
    {
        var options = new NetSecureHeadersOptions();
        options.PathPolicies.Add(new PathPolicyOptions
        {
            PathPrefix = "/api",
            Options = new NetSecureHeadersOptions()
        });
        var metrics = new SafeWebCoreMetrics();
        var middleware = CreateMiddleware(options, metrics: metrics);

        long total = 0;
        using var listener = new MeterListener();
        listener.SetMeasurementEventCallback<long>((instrument, measurement, _, _) =>
        {
            if (ReferenceEquals(instrument, metrics.PathPolicyMatches))
            {
                Interlocked.Add(ref total, measurement);
            }
        });
        listener.EnableMeasurementEvents(metrics.PathPolicyMatches);
        listener.Start();

        var context = new DefaultHttpContext();
        context.Request.Path = "/api/orders";
        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal(1, Interlocked.Read(ref total));
    }

    [Fact]
    public async Task HeadersAppliedEventReportsGlobalReportOnlyMode()
    {
        var sink = new RecordingEventSink();
        var options = new NetSecureHeadersOptions { UseCspReportOnly = true };
        var middleware = CreateMiddleware(options, dispatcher: new SecurityEventDispatcher([sink]));

        await middleware.InvokeAsync(new DefaultHttpContext(), _ => Task.CompletedTask);

        var applied = sink.Events.First(e => e.EventType == SecurityEventType.HeadersApplied);
        Assert.True((bool)applied.Properties["UseReportOnly"]!);
    }

    [Fact]
    public async Task EndpointEnforceModeEmitsEnforcingCspHeader()
    {
        var middleware = CreateMiddleware(new NetSecureHeadersOptions());
        var context = new DefaultHttpContext();
        context.SetEndpoint(new Endpoint(
            requestDelegate: null,
            new EndpointMetadataCollection(new CspModeAttribute(CspEndpointMode.Enforce)),
            displayName: "enforce"));

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.True(context.Response.Headers.ContainsKey(HeaderNames.ContentSecurityPolicy));
        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.ContentSecurityPolicyReportOnly));
    }

    [Fact]
    public async Task EndpointReportOnlyModeEmitsReportOnlyCspHeader()
    {
        var middleware = CreateMiddleware(new NetSecureHeadersOptions());
        var context = new DefaultHttpContext();
        context.SetEndpoint(new Endpoint(
            requestDelegate: null,
            new EndpointMetadataCollection(new CspModeAttribute(CspEndpointMode.ReportOnly)),
            displayName: "report-only"));

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.True(context.Response.Headers.ContainsKey(HeaderNames.ContentSecurityPolicyReportOnly));
        Assert.False(context.Response.Headers.ContainsKey(HeaderNames.ContentSecurityPolicy));
    }

    [Fact]
    public async Task CustomPoliciesAreApplied()
    {
        var options = new NetSecureHeadersOptions();
        options.CustomPolicies.Add(new HeaderSettingPolicy());
        var middleware = CreateMiddleware(options);
        var context = new DefaultHttpContext();

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal("applied", context.Response.Headers["X-Custom-Policy"].ToString());
    }

    private static NetSecureHeadersMiddleware CreateMiddleware(
        NetSecureHeadersOptions options,
        SecurityEventDispatcher? dispatcher = null,
        SafeWebCoreMetrics? metrics = null)
        => new(new StubNonceService(), ExtOptions.Create(options), dispatcher ?? EmptyDispatcher(), metrics);

    private static SecurityEventDispatcher EmptyDispatcher() => new([]);

    private sealed class StubNonceService : INonceService
    {
        public string GenerateNonce() => "test-nonce";
    }

    private sealed class RecordingEventSink : ISecurityEventSink
    {
        public List<SecurityEvent> Events { get; } = [];

        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken = default)
        {
            Events.Add(securityEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class HeaderSettingPolicy : IHeaderPolicy
    {
        public void Apply(HttpResponse response) => response.Headers["X-Custom-Policy"] = "applied";
    }
}
