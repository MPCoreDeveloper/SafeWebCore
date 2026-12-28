using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Middleware;
using SafeWebCore.RequestBlocking.Models;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// The opt-in auto-ban: repeat offenders stop costing a rule evaluation and expire again.
/// </summary>
public sealed class RequestBlockingAutoBanTests
{
    [Fact]
    public async Task RepeatBlockedRequestsEscalateToAutoBan()
    {
        var options = CreateOptions(threshold: 3);
        options.BlockUserAgentTokens("scanner");

        var timeProvider = new ManualTimeProvider();
        var banStore = new InMemoryIpBanStore(timeProvider);
        var sink = new CapturingSink();
        var next = new RecordingNext();
        var middleware = MiddlewareTestHost.CreateMiddleware(
            options, next.Delegate, timeProvider, banStore, sinks: [sink]);

        for (var i = 0; i < 3; i++)
        {
            var blocked = MiddlewareTestHost.CreateContext(userAgent: "scanner/1.0");
            await middleware.InvokeAsync(blocked);
            Assert.Equal(
                BlockReason.UserAgent.ToString(),
                blocked.Response.Headers[RequestBlockingMiddleware.BlockedReasonHeaderName].ToString());
        }

        var banned = MiddlewareTestHost.CreateContext(userAgent: "scanner/1.0");
        await middleware.InvokeAsync(banned);

        Assert.False(next.WasCalled);
        Assert.Equal(
            BlockReason.AutoBan.ToString(),
            banned.Response.Headers[RequestBlockingMiddleware.BlockedReasonHeaderName].ToString());
        Assert.True(banStore.IsBanned(System.Net.IPAddress.Parse("203.0.113.7")));
        Assert.Contains(sink.Events, e => e.Reason == BlockReason.AutoBan);
    }

    [Fact]
    public async Task BanExpiresAndAllowsTrafficAgain()
    {
        var options = CreateOptions(threshold: 1);
        options.BlockUserAgentTokens("scanner");

        var timeProvider = new ManualTimeProvider();
        var banStore = new InMemoryIpBanStore(timeProvider);
        var next = new RecordingNext();
        var middleware = MiddlewareTestHost.CreateMiddleware(options, next.Delegate, timeProvider, banStore);

        await middleware.InvokeAsync(MiddlewareTestHost.CreateContext(userAgent: "scanner/1.0"));

        var whileBanned = MiddlewareTestHost.CreateContext(userAgent: "Mozilla/5.0");
        await middleware.InvokeAsync(whileBanned);
        Assert.False(next.WasCalled);

        timeProvider.Advance(TimeSpan.FromMinutes(31));

        var afterBan = MiddlewareTestHost.CreateContext(userAgent: "Mozilla/5.0");
        await middleware.InvokeAsync(afterBan);

        Assert.True(next.WasCalled);
    }

    [Fact]
    public async Task SuspiciousStatusCodesEscalateToAutoBanWhenEnabled()
    {
        var options = CreateOptions(threshold: 2, countSuspiciousStatusCodes: true);

        var timeProvider = new ManualTimeProvider();
        RequestDelegate notFound = context =>
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        };
        var middleware = MiddlewareTestHost.CreateMiddleware(options, notFound, timeProvider);

        await middleware.InvokeAsync(MiddlewareTestHost.CreateContext());
        await middleware.InvokeAsync(MiddlewareTestHost.CreateContext());

        var blocked = MiddlewareTestHost.CreateContext();
        await middleware.InvokeAsync(blocked);

        Assert.Equal(StatusCodes.Status403Forbidden, blocked.Response.StatusCode);
    }

    [Fact]
    public async Task SuspiciousStatusCodesDoNotCountWhenDisabled()
    {
        var options = CreateOptions(threshold: 2, countSuspiciousStatusCodes: false);

        var timeProvider = new ManualTimeProvider();
        RequestDelegate notFound = context =>
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        };
        var middleware = MiddlewareTestHost.CreateMiddleware(options, notFound, timeProvider);

        await middleware.InvokeAsync(MiddlewareTestHost.CreateContext());
        await middleware.InvokeAsync(MiddlewareTestHost.CreateContext());

        var third = MiddlewareTestHost.CreateContext();
        await middleware.InvokeAsync(third);

        Assert.Equal(StatusCodes.Status404NotFound, third.Response.StatusCode);
    }

    [Fact]
    public async Task DisabledAutoBanNeverBans()
    {
        var options = new RequestBlockingOptions { EmitBlockReasonHeader = true };
        options.BlockUserAgentTokens("scanner");

        var timeProvider = new ManualTimeProvider();
        var banStore = new InMemoryIpBanStore(timeProvider);
        var middleware = MiddlewareTestHost.CreateMiddleware(
            options, new RecordingNext().Delegate, timeProvider, banStore);

        for (var i = 0; i < 20; i++)
        {
            await middleware.InvokeAsync(MiddlewareTestHost.CreateContext(userAgent: "scanner/1.0"));
        }

        var last = MiddlewareTestHost.CreateContext(userAgent: "scanner/1.0");
        await middleware.InvokeAsync(last);

        Assert.Equal(
            BlockReason.UserAgent.ToString(),
            last.Response.Headers[RequestBlockingMiddleware.BlockedReasonHeaderName].ToString());
        Assert.False(banStore.IsBanned(System.Net.IPAddress.Parse("203.0.113.7")));
    }

    private static RequestBlockingOptions CreateOptions(int threshold, bool countSuspiciousStatusCodes = false)
        => new()
        {
            EmitBlockReasonHeader = true,
            AutoBan = new AutoBanOptions
            {
                Enabled = true,
                Threshold = threshold,
                Window = TimeSpan.FromMinutes(5),
                BanDuration = TimeSpan.FromMinutes(30),
                CountBlockedRequests = true,
                CountSuspiciousStatusCodes = countSuspiciousStatusCodes
            }
        };
}
