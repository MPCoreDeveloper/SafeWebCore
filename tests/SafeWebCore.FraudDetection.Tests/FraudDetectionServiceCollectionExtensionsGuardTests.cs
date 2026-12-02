using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SafeWebCore.FraudDetection.Extensions;
using SafeWebCore.FraudDetection.Options;

#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// The argument guards of every fraud-detection DI extension overload.
/// </summary>
public sealed class FraudDetectionServiceCollectionExtensionsGuardTests
{
    [Fact]
    public void EmptyOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddSafeWebCoreFraudDetection();
        });
    }

    [Fact]
    public void ConfigurationOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddSafeWebCoreFraudDetection(new ConfigurationBuilder().Build());
        });
    }

    [Fact]
    public void ConfigurationOverloadRejectsNullConfiguration()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ServiceCollection().AddSafeWebCoreFraudDetection((IConfiguration)null!);
        });
    }

    [Fact]
    public void ConfigurationOverloadRejectsBlankSectionName()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new ServiceCollection().AddSafeWebCoreFraudDetection(new ConfigurationBuilder().Build(), "  ");
        });
    }

    [Fact]
    public void ConfigureOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddSafeWebCoreFraudDetection((Action<FraudDetectionOptions>)(_ => { }));
        });
    }

    [Fact]
    public void ConfigureOverloadRejectsNullConfigure()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ServiceCollection().AddSafeWebCoreFraudDetection((Action<FraudDetectionOptions>)null!);
        });
    }

    [Fact]
    public void LegacyOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddSafeWebCoreFraudDetection((Action<WesternDetectorOptions>?)null);
        });
    }

    [Fact]
    public void NamedOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddSafeWebCoreFraudDetection("name", (Action<WesternDetectorOptions>)(_ => { }));
        });
    }

    [Fact]
    public void NamedOverloadRejectsBlankName()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new ServiceCollection().AddSafeWebCoreFraudDetection("  ", (Action<WesternDetectorOptions>)(_ => { }));
        });
    }

    [Fact]
    public void NamedOverloadRejectsNullConfigure()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ServiceCollection().AddSafeWebCoreFraudDetection("name", (Action<WesternDetectorOptions>)null!);
        });
    }

    [Fact]
    public void ConsumerOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddPenTestAuthorizationNotificationConsumer<TestNotificationConsumer>();
        });
    }

    [Fact]
    public void MailClientOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddPenTestAuthorizationNotificationMailClient<TestMailClient>();
        });
    }

    [Fact]
    public void EventSinkOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddFraudEventSink<TestFraudEventSink>();
        });
    }

    [Fact]
    public void WebhookOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddFraudWebhookSink("https://example.com/fraud");
        });
    }

    [Fact]
    public void WebhookOverloadRejectsBlankUrl()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new ServiceCollection().AddFraudWebhookSink("  ");
        });
    }
}
