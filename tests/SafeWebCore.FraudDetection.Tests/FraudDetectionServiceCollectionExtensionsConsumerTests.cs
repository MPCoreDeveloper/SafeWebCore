using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Extensions;
using SafeWebCore.FraudDetection.Infrastructure;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Registration of the opt-in sinks, consumers and mail client in the fraud-detection DI extensions.
/// </summary>
public sealed class FraudDetectionServiceCollectionExtensionsConsumerTests
{
    [Fact]
    public void AddFraudEventSinkRegistersTheSink()
    {
        using var provider = FraudDiTestSupport.Build(s =>
        {
            s.AddSafeWebCoreFraudDetection();
            s.AddFraudEventSink<TestFraudEventSink>();
        });

        Assert.Contains(provider.GetServices<IFraudEventSink>(), sink => sink is TestFraudEventSink);
    }

    [Fact]
    public void AddFraudWebhookSinkRegistersTheSinkAndHttpClientFactory()
    {
        using var provider = FraudDiTestSupport.Build(s =>
        {
            s.AddSafeWebCoreFraudDetection();
            s.AddFraudWebhookSink("https://example.com/fraud");
        });

        Assert.Contains(provider.GetServices<IFraudEventSink>(), sink => sink is WebhookFraudEventSink);
        Assert.NotNull(provider.GetRequiredService<IHttpClientFactory>());
    }

    [Fact]
    public void AddPenTestNotificationConsumerRegistersTheConsumer()
    {
        using var provider = FraudDiTestSupport.Build(s =>
        {
            s.AddSafeWebCoreFraudDetection();
            s.AddPenTestAuthorizationNotificationConsumer<TestNotificationConsumer>();
        });

        Assert.Contains(
            provider.GetServices<IPenTestAuthorizationNotificationConsumer>(),
            consumer => consumer is TestNotificationConsumer);
    }

    [Fact]
    public void AddPenTestMailClientRegistersTheClientAndItsConsumer()
    {
        using var provider = FraudDiTestSupport.Build(s =>
        {
            s.AddSafeWebCoreFraudDetection();
            s.AddPenTestAuthorizationNotificationMailClient<TestMailClient>();
        });

        Assert.IsType<TestMailClient>(provider.GetRequiredService<IPenTestAuthorizationNotificationMailClient>());
        Assert.Contains(
            provider.GetServices<IPenTestAuthorizationNotificationConsumer>(),
            consumer => consumer is MailClientPenTestAuthorizationNotificationConsumer);
    }
}
