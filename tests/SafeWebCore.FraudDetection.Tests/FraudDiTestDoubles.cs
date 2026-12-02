using Microsoft.Extensions.DependencyInjection;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

namespace SafeWebCore.FraudDetection.Tests;

internal sealed class TestFraudEventSink : IFraudEventSink
{
    public void OnFraudEvent(FraudEvent fraudEvent) { _ = fraudEvent; }
}

internal sealed class TestNotificationConsumer : IPenTestAuthorizationNotificationConsumer
{
    public void OnAuthorizationCheck(PenTestAuthorizationNotification notification) { _ = notification; }
}

internal sealed class TestMailClient : IPenTestAuthorizationNotificationMailClient
{
    public void SendAuthorizationCheck(PenTestAuthorizationNotification notification) { _ = notification; }
}

/// <summary>
/// Builds a service provider with fraud detection registered. The e-mail check is disarmed so a
/// default configuration passes the validator (it would otherwise require recipients).
/// </summary>
internal static class FraudDiTestSupport
{
    internal static ServiceProvider Build(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<FraudDetectionOptions>(options =>
            options.PenTestDetection.SendAuthorizationCheckEmail = false);

        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }
}
