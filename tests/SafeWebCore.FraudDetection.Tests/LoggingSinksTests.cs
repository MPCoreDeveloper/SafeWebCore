using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Infrastructure;
using SafeWebCore.FraudDetection.Models;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// The default logging sinks: they emit when logging is enabled and ignore a null payload.
/// </summary>
public sealed class LoggingSinksTests
{
    [Fact]
    public void PenTestSenderThrowsOnNullNotification()
    {
        var sender = new LoggingPenTestAuthorizationNotificationSender(
            new CapturingLogger<LoggingPenTestAuthorizationNotificationSender>());

        Assert.Throws<ArgumentNullException>(() => sender.OnAuthorizationCheck(null!));
    }

    [Fact]
    public void PenTestSenderLogsWhenEnabled()
    {
        var logger = new CapturingLogger<LoggingPenTestAuthorizationNotificationSender>();
        var sender = new LoggingPenTestAuthorizationNotificationSender(logger);

        sender.OnAuthorizationCheck(new PenTestAuthorizationNotification
        {
            Recipients = ["soc@example.com"],
            Subject = "Authorized?",
            Triggers = ["scanner_zap_header"],
            IpAddress = "203.0.113.9",
            RequestPath = "/wp-admin",
            TenantId = "t1",
        });

        Assert.Contains(logger.Messages, message => message.Contains("Potential scanner activity", StringComparison.Ordinal));
        Assert.Contains(logger.Messages, message => message.Contains("soc@example.com", StringComparison.Ordinal));
        Assert.Contains(logger.Messages, message => message.Contains("scanner_zap_header", StringComparison.Ordinal));
    }

    [Fact]
    public void FraudEventSinkIgnoresNullReport()
    {
        var sink = new LoggingFraudEventSink(new CapturingLogger<LoggingFraudEventSink>());

        var exception = Record.Exception(() => sink.OnFraudEvent(new FraudEvent { Report = null! }));

        Assert.Null(exception);
    }

    [Fact]
    public void FraudEventSinkLogsWhenEnabled()
    {
        var logger = new CapturingLogger<LoggingFraudEventSink>();
        var sink = new LoggingFraudEventSink(logger);

        sink.OnFraudEvent(new FraudEvent
        {
            Report = new FraudReport { Verdict = FraudVerdict.Suspicious, SuspicionScore = 40 },
        });

        Assert.Contains(logger.Messages, message => message.Contains("FraudEvent", StringComparison.Ordinal));
    }
}
