using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Extensions;
using SafeWebCore.FraudDetection.Infrastructure;
using SafeWebCore.FraudDetection.Options;

#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Registration and detector-selection behaviour of the fraud-detection DI extensions.
/// </summary>
public sealed class FraudDetectionServiceCollectionExtensionsTests
{
    [Fact]
    public void CoreServicesResolve()
    {
        using var provider = FraudDiTestSupport.Build(s => s.AddSafeWebCoreFraudDetection());

        Assert.NotNull(provider.GetRequiredService<IFraudDetector>());
        Assert.NotNull(provider.GetRequiredService<IPenTestAuthorizationNotificationSender>());
        Assert.NotNull(provider.GetRequiredService<SafeWebCoreFraudMetrics>());
        Assert.NotNull(provider.GetRequiredService<TimeProvider>());
        Assert.NotNull(provider.GetRequiredService<IFraudEventDispatcher>());
    }

    [Fact]
    public void SelectsGeoDetectorWhenEnabled()
    {
        using var provider = FraudDiTestSupport.Build(s =>
            s.AddSafeWebCoreFraudDetection(options => options.EnableGeoCulturalConsistency = true));

        Assert.IsType<GeoCulturalConsistencyDetector>(provider.GetRequiredService<IFraudDetector>());
    }

    [Fact]
    public void SelectsWesternDetectorByDefault()
    {
        using var provider = FraudDiTestSupport.Build(s => s.AddSafeWebCoreFraudDetection());

        Assert.IsType<WesternImpersonationDetector>(provider.GetRequiredService<IFraudDetector>());
    }

    [Fact]
    public void ConfigurationOverloadBindsOptions()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SafeWebCore:FraudDetection:EnableGeoCulturalConsistency"] = "true",
        }).Build();

        using var provider = FraudDiTestSupport.Build(s => s.AddSafeWebCoreFraudDetection(configuration));

        Assert.True(provider.GetRequiredService<IOptions<FraudDetectionOptions>>().Value.EnableGeoCulturalConsistency);
        Assert.IsType<GeoCulturalConsistencyDetector>(provider.GetRequiredService<IFraudDetector>());
    }

    [Fact]
    public void LegacyConfigureOverloadEnablesWesternAndDisablesPenTest()
    {
        using var provider = FraudDiTestSupport.Build(s =>
            s.AddSafeWebCoreFraudDetection((Action<WesternDetectorOptions>?)null));

        var options = provider.GetRequiredService<IOptions<FraudDetectionOptions>>().Value;

        Assert.True(options.EnableWesternImpersonation);
        Assert.False(options.EnablePenTestDetection);
    }

    [Fact]
    public void NamedLegacyOverloadRegistersNamedOptions()
    {
        using var provider = FraudDiTestSupport.Build(s =>
            s.AddSafeWebCoreFraudDetection("tenant", w => w.MediumSuspicionThreshold = 40));

        Assert.Equal(40, provider.GetRequiredService<IOptionsMonitor<WesternDetectorOptions>>()
            .Get("tenant").MediumSuspicionThreshold);
    }

    [Fact]
    public void TryAddKeepsACustomNotificationSender()
    {
        var custom = new RecordingPenTestSender();
        using var provider = FraudDiTestSupport.Build(s =>
        {
            s.AddSingleton<IPenTestAuthorizationNotificationSender>(custom);
            s.AddSafeWebCoreFraudDetection();
        });

        Assert.Same(custom, provider.GetRequiredService<IPenTestAuthorizationNotificationSender>());
    }

    [Fact]
    public void RegistrationReturnsTheSameServiceCollection()
    {
        var services = new ServiceCollection();

        Assert.Same(services, services.AddSafeWebCoreFraudDetection());
    }
}
