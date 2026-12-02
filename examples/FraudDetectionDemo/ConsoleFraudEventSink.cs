using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Models;

namespace FraudDetectionDemo;

/// <summary>
/// Demo sink that logs every fraud event; a real app would forward it to e-mail, metrics or a webhook.
/// </summary>
internal sealed partial class ConsoleFraudEventSink(ILogger<ConsoleFraudEventSink> logger) : IFraudEventSink
{
    public void OnFraudEvent(FraudEvent fraudEvent)
    {
        if (fraudEvent?.Report is not { } report)
            return;

        // Pre-compute the enum strings so no method invocation runs when logging is disabled (CA1873).
        var verdict = report.Verdict.ToString();
        var risk = report.Risk.Level.ToString();
        var action = report.RecommendedAction.ToString();

        LogFraudEvent(logger, verdict, report.SuspicionScore, risk, action, report.Triggers.Count);
    }

    [LoggerMessage(
        EventId = 3001,
        Level = LogLevel.Information,
        Message = "FraudEvent verdict={Verdict} score={Score} risk={Risk} action={Action} triggers={TriggerCount}")]
    private static partial void LogFraudEvent(
        ILogger logger,
        string verdict,
        int score,
        string risk,
        string action,
        int triggerCount);
}
