using System.Diagnostics.Metrics;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SafeWebCore.Abstractions;
using SafeWebCore.Infrastructure;
using SafeWebCore.Models;

namespace SafeWebCore.Tests;

/// <summary>
/// Direct <see cref="CspReportMiddleware.InvokeAsync"/> tests that pin the guards, the request gate,
/// directive validation, the telemetry event mapping and the metrics counter.
/// </summary>
public sealed class CspReportMiddlewareUnitTests
{
    [Fact]
    public void ConstructorRejectsNullLogger()
    {
        Assert.Throws<ArgumentNullException>(() => new CspReportMiddleware(null!, []));
    }

    [Fact]
    public void ConstructorRejectsNullSinks()
    {
        Assert.Throws<ArgumentNullException>(() => new CspReportMiddleware(NullLogger<CspReportMiddleware>.Instance, null!));
    }

    [Fact]
    public async Task InvokeRejectsNullContext()
    {
        var middleware = CreateMiddleware();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => middleware.InvokeAsync(null!, _ => Task.CompletedTask));
    }

    [Fact]
    public async Task InvokeRejectsNullNext()
    {
        var middleware = CreateMiddleware();
        var context = CreateContext("POST", "/csp-report", "{}");

        await Assert.ThrowsAsync<ArgumentNullException>(() => middleware.InvokeAsync(context, null!));
    }

    [Theory]
    [InlineData("POST", "/other")]
    [InlineData("GET", "/csp-report")]
    [InlineData("GET", "/")]
    public async Task NonReportRequestFallsThroughToNext(string method, string path)
    {
        var middleware = CreateMiddleware();
        var context = CreateContext(method, path, string.Empty);
        var nextCalled = false;

        await middleware.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Fact]
    public async Task ValidWrappedReportReturnsNoContentAndMapsEveryField()
    {
        var sink = new RecordingCspReportSink();
        var middleware = CreateMiddleware(sinks: [sink]);
        const string payload = """
            {
              "csp-report": {
                "document-uri": "https://example.com/page",
                "referrer": "https://ref.example/",
                "violated-directive": "script-src-elem",
                "effective-directive": "script-src",
                "original-policy": "default-src 'self'",
                "blocked-uri": "https://evil.example/script.js",
                "disposition": "enforce",
                "status-code": 200,
                "source-file": "https://example.com/app.js",
                "line-number": 12,
                "column-number": 34,
                "script-sample": "alert(1)"
              }
            }
            """;
        var context = CreateContext("POST", "/csp-report", payload);

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal(StatusCodes.Status204NoContent, context.Response.StatusCode);
        var report = Assert.Single(sink.Reports);
        Assert.Equal("https://example.com/page", report.DocumentUri);
        Assert.Equal("https://ref.example/", report.Referrer);
        Assert.Equal("script-src-elem", report.ViolatedDirective);
        Assert.Equal("script-src", report.EffectiveDirective);
        Assert.Equal("default-src 'self'", report.OriginalPolicy);
        Assert.Equal("https://evil.example/script.js", report.BlockedUri);
        Assert.Equal("enforce", report.Disposition);
        Assert.Equal(200, report.StatusCode);
        Assert.Equal("https://example.com/app.js", report.SourceFile);
        Assert.Equal(12, report.LineNumber);
        Assert.Equal(34, report.ColumnNumber);
        Assert.Equal("alert(1)", report.Sample);
    }

    [Fact]
    public async Task FlatUnwrappedReportIsAccepted()
    {
        var sink = new RecordingCspReportSink();
        var middleware = CreateMiddleware(sinks: [sink]);
        var context = CreateContext("POST", "/csp-report", """{"violated-directive":"script-src"}""");

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal(StatusCodes.Status204NoContent, context.Response.StatusCode);
        Assert.Single(sink.Reports);
    }

    [Fact]
    public async Task ReportWithOnlyEffectiveDirectiveIsAccepted()
    {
        var middleware = CreateMiddleware();
        const string payload = """{"csp-report":{"effective-directive":"script-src"}}""";
        var context = CreateContext("POST", "/csp-report", payload);

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal(StatusCodes.Status204NoContent, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("""{"csp-report":{"violated-directive":"","effective-directive":""}}""")]
    [InlineData("""{"csp-report":{"violated-directive":"   ","effective-directive":"  "}}""")]
    [InlineData("""{"csp-report":{"document-uri":"https://example.com/"}}""")]
    public async Task ReportWithoutUsableDirectiveReturnsBadRequest(string payload)
    {
        var middleware = CreateMiddleware();
        var context = CreateContext("POST", "/csp-report", payload);

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvalidJsonReturnsBadRequest()
    {
        var middleware = CreateMiddleware();
        var context = CreateContext("POST", "/csp-report", "{ invalid");

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task ViolationEventUsesEffectiveDirectiveAndDisposition()
    {
        var eventSink = new RecordingSecurityEventSink();
        var dispatcher = new SecurityEventDispatcher([eventSink]);
        var middleware = CreateMiddleware(dispatcher: dispatcher);
        const string payload = """
            {"csp-report":{"effective-directive":"script-src","blocked-uri":"https://evil/","disposition":"report","document-uri":"https://example.com/"}}
            """;
        var context = CreateContext("POST", "/csp-report", payload);

        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        var violation = Assert.Single(eventSink.Events);
        Assert.Equal(SecurityEventType.CspViolation, violation.EventType);
        Assert.Equal("https://example.com/", violation.Path);
        Assert.Equal("script-src", violation.Properties["ViolatedDirective"]);
        Assert.Equal("https://evil/", violation.Properties["BlockedUri"]);
        Assert.Equal("report", violation.Properties["Disposition"]);
    }

    [Fact]
    public async Task CspViolationCounterIncrementsOnValidReport()
    {
        var metrics = new SafeWebCoreMetrics();
        var middleware = CreateMiddleware(metrics: metrics);

        long total = 0;
        using var listener = new MeterListener();
        listener.SetMeasurementEventCallback<long>((instrument, measurement, _, _) =>
        {
            if (ReferenceEquals(instrument, metrics.CspViolations))
            {
                Interlocked.Add(ref total, measurement);
            }
        });
        listener.EnableMeasurementEvents(metrics.CspViolations);
        listener.Start();

        var context = CreateContext("POST", "/csp-report", """{"violated-directive":"script-src"}""");
        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal(StatusCodes.Status204NoContent, context.Response.StatusCode);
        Assert.Equal(1, Interlocked.Read(ref total));
    }

    private static CspReportMiddleware CreateMiddleware(
        IEnumerable<ICspReportSink>? sinks = null,
        SecurityEventDispatcher? dispatcher = null,
        SafeWebCoreMetrics? metrics = null)
        => new(NullLogger<CspReportMiddleware>.Instance, sinks ?? [], dispatcher, metrics);

    private static DefaultHttpContext CreateContext(string method, string path, string body)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        return context;
    }

    private sealed class RecordingCspReportSink : ICspReportSink
    {
        public List<CspViolationReport> Reports { get; } = [];

        public Task WriteAsync(CspViolationReport report, CancellationToken cancellationToken = default)
        {
            Reports.Add(report);
            return Task.CompletedTask;
        }
    }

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
