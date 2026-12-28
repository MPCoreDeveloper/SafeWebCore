using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Middleware;
using SafeWebCore.RequestBlocking.Models;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// Deterministic clock so auto-ban windows and expiry can be tested without waiting.
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; private set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;

    public void Advance(TimeSpan delta) => UtcNow += delta;
}

/// <summary>
/// Minimal <see cref="IOptionsMonitor{T}"/> so a test controls the exact options instance.
/// </summary>
internal sealed class StubOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    where T : class
{
    public T CurrentValue { get; } = value;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

internal sealed class CapturingSink : IBlockedRequestSink
{
    public List<BlockedRequestEvent> Events { get; } = [];

    public void OnBlockedRequest(BlockedRequestEvent blockedRequest) => Events.Add(blockedRequest);
}

internal sealed class ThrowingSink : IBlockedRequestSink
{
    public void OnBlockedRequest(BlockedRequestEvent blockedRequest)
        => throw new InvalidOperationException("sink failure");
}

internal sealed class StubCountryResolver(string? countryCode) : IClientCountryResolver
{
    public string? CountryCode { get; set; } = countryCode;

    public string? GetCountryCode(IPAddress ipAddress) => CountryCode;
}

/// <summary>
/// Parameterless resolver, so the DI container can construct it when a test replaces the default.
/// </summary>
internal sealed class FixedCountryResolver : IClientCountryResolver
{
    public string? CountryCode { get; set; }

    public string? GetCountryCode(IPAddress ipAddress) => CountryCode;
}

internal sealed class RecordingNext
{
    public bool WasCalled { get; private set; }

    public RequestDelegate Delegate => _ =>
    {
        WasCalled = true;
        return Task.CompletedTask;
    };
}

internal static class MiddlewareTestHost
{
    public static HttpContext CreateContext(
        string ipAddress = "203.0.113.7",
        string path = "/",
        string method = "GET",
        string userAgent = "Mozilla/5.0")
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(ipAddress);
        context.Request.Path = path;
        context.Request.Method = method;
        context.Request.Headers.UserAgent = userAgent;
        context.Response.Body = new MemoryStream();
        return context;
    }

    /// <summary>
    /// Reads the response body a middleware wrote into the in-memory <see cref="HttpResponse.Body"/>.
    /// </summary>
    /// <param name="context">The context whose body is read.</param>
    /// <returns>The body as text.</returns>
    public static async Task<string> ReadResponseBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        return await reader.ReadToEndAsync();
    }

    public static RequestBlockingMiddleware CreateMiddleware(
        RequestBlockingOptions options,
        RequestDelegate next,
        ManualTimeProvider? timeProvider = null,
        IIpBanStore? banStore = null,
        IClientCountryResolver? countryResolver = null,
        IEnumerable<IBlockedRequestSink>? sinks = null,
        RequestBlockingMetrics? metrics = null)
    {
        timeProvider ??= new ManualTimeProvider();
        metrics ??= new RequestBlockingMetrics();

        return new RequestBlockingMiddleware(
            next,
            new StubOptionsMonitor<RequestBlockingOptions>(options),
            countryResolver ?? new StubCountryResolver(null),
            banStore ?? new InMemoryIpBanStore(timeProvider),
            new BlockedRequestDispatcher(sinks ?? [], metrics),
            metrics,
            timeProvider);
    }
}
