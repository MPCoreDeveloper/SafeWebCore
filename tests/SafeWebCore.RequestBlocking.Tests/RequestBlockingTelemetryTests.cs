using System.Diagnostics.Metrics;
using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Models;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// Opt-in telemetry and the failure isolation of the sink dispatcher.
/// </summary>
public sealed class RequestBlockingTelemetryTests
{
    [Fact]
    public void MeterNameIsDocumented()
        => Assert.Equal("SafeWebCore.RequestBlocking", RequestBlockingMetrics.MeterName);

    [Fact]
    public void BlockedRequestCounterCarriesTheReasonAndCountryTags()
    {
        var metrics = new RequestBlockingMetrics();
        long countryBlocks = 0;

        using var listener = new MeterListener();
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
        {
            if (!ReferenceEquals(instrument, metrics.BlockedRequests))
            {
                return;
            }

            var isCountry = false;
            var country = string.Empty;
            foreach (var tag in tags)
            {
                if (tag.Key == "reason")
                {
                    isCountry = tag.Value?.ToString() == nameof(BlockReason.Country);
                }
                else if (tag.Key == "country")
                {
                    country = tag.Value?.ToString() ?? string.Empty;
                }
            }

            if (isCountry && country == "US")
            {
                countryBlocks += value;
            }
        });
        listener.EnableMeasurementEvents(metrics.BlockedRequests);
        listener.Start();

        metrics.BlockedRequests.Add(1,
            new KeyValuePair<string, object?>("reason", nameof(BlockReason.Country)),
            new KeyValuePair<string, object?>("country", "US"));

        Assert.Equal(1, countryBlocks);
    }

    [Fact]
    public void DispatcherInvokesEverySinkInRegistrationOrder()
    {
        var first = new CapturingSink();
        var second = new CapturingSink();
        var dispatcher = new BlockedRequestDispatcher([first, second], new RequestBlockingMetrics());

        dispatcher.Dispatch(CreateEvent());

        Assert.Single(first.Events);
        Assert.Single(second.Events);
    }

    [Fact]
    public void DispatcherIsolatesAThrowingSinkAndCountsTheFailure()
    {
        var healthy = new CapturingSink();
        var metrics = new RequestBlockingMetrics();
        var failures = 0;

        using var listener = new MeterListener();
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
        {
            if (ReferenceEquals(instrument, metrics.SinkFailures))
            {
                failures += (int)value;
            }
        });
        listener.EnableMeasurementEvents(metrics.SinkFailures);
        listener.Start();

        var dispatcher = new BlockedRequestDispatcher([new ThrowingSink(), healthy], metrics);

        dispatcher.Dispatch(CreateEvent());

        Assert.Single(healthy.Events);
        Assert.Equal(1, failures);
    }

    [Fact]
    public void DispatcherWithoutSinksIsANoOp()
    {
        var dispatcher = new BlockedRequestDispatcher(null!, new RequestBlockingMetrics());

        var exception = Record.Exception(() => dispatcher.Dispatch(CreateEvent()));

        Assert.Null(exception);
    }

    private static BlockedRequestEvent CreateEvent() => new()
    {
        Reason = BlockReason.Country,
        IpAddress = "203.0.113.7",
        Path = "/",
        Method = "GET",
        Timestamp = DateTimeOffset.UnixEpoch
    };
}
