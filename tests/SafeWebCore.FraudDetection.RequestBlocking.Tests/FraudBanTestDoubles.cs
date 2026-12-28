using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.RequestBlocking.Infrastructure;
using SafeWebCore.FraudDetection.RequestBlocking.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Infrastructure;

namespace SafeWebCore.FraudDetection.RequestBlocking.Tests;

/// <summary>
/// Deterministic clock so ban expiry can be tested without waiting.
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; private set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;

    public void Advance(TimeSpan delta) => UtcNow += delta;
}

internal sealed class StubOptionsMonitor<T>(T value) : IOptionsMonitor<T>
    where T : class
{
    public T CurrentValue { get; } = value;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

internal static class FraudBanTestHost
{
    public static FraudEvent CreateEvent(
        RecommendedAction recommendedAction = RecommendedAction.NoAction,
        RiskLevel riskLevel = RiskLevel.Low,
        int suspicionScore = 0,
        bool scannerDetected = false,
        bool authorizedPenTest = false,
        bool detectionBypassed = false,
        string? fingerprintIpAddress = null)
    {
        var report = new FraudReport
        {
            RecommendedAction = recommendedAction,
            SuspicionScore = suspicionScore,
            Risk = new RiskScore { Score = suspicionScore, Level = riskLevel },
            IsPenTestScannerDetected = scannerDetected,
            IsAuthorizedPenTest = authorizedPenTest,
            IsDetectionBypassed = detectionBypassed
        };

        return new FraudEvent
        {
            Report = report,
            Fingerprint = fingerprintIpAddress is null
                ? null
                : new ClientFingerprintData { IpAddress = fingerprintIpAddress },
            Timestamp = DateTimeOffset.UnixEpoch
        };
    }

    public static (FraudBanEventSink Sink, InMemoryIpBanStore Store) CreateSink(
        FraudBanBridgeOptions? options = null,
        ManualTimeProvider? timeProvider = null,
        string? requestIpAddress = "203.0.113.7")
    {
        timeProvider ??= new ManualTimeProvider();
        var store = new InMemoryIpBanStore(timeProvider);
        var accessor = new HttpContextAccessor();

        if (requestIpAddress is not null)
        {
            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = IPAddress.Parse(requestIpAddress);
            accessor.HttpContext = context;
        }

        var sink = new FraudBanEventSink(
            store,
            new StubOptionsMonitor<FraudBanBridgeOptions>(options ?? new FraudBanBridgeOptions()),
            accessor,
            NullLogger<FraudBanEventSink>.Instance);

        return (sink, store);
    }
}
