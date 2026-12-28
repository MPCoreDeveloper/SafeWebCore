using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Extensions;
using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// DI wiring of the package: every registration overload, the extension points and the guards.
/// </summary>
public sealed class RequestBlockingServiceCollectionExtensionsTests
{
    [Fact]
    public void RegistrationAddsTheCoreServices()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSafeWebCoreRequestBlocking()
            .BuildServiceProvider();

        Assert.IsType<InMemoryIpBanStore>(provider.GetRequiredService<IIpBanStore>());
        Assert.NotNull(provider.GetRequiredService<RequestBlockingMetrics>());
        Assert.NotNull(provider.GetRequiredService<BlockedRequestDispatcher>());
        Assert.IsType<NullClientCountryResolver>(provider.GetRequiredService<IClientCountryResolver>());
        Assert.Same(TimeProvider.System, provider.GetRequiredService<TimeProvider>());
        Assert.Single(provider.GetServices<IBlockedRequestSink>());
    }

    [Fact]
    public void RegistrationValidatesOnBuildLikeDevelopmentDoes()
    {
        // Regression: a convention-based middleware (constructor takes RequestDelegate) must not be registered as a
        // service, or ValidateOnBuild throws while building the host in Development.
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSafeWebCoreRequestBlocking()
            .BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true
            });

        Assert.NotNull(provider.GetRequiredService<IIpBanStore>());
    }

    [Fact]
    public void ConfigureOverloadAppliesTheOptions()
    {
        using var provider = new ServiceCollection()
            .AddSafeWebCoreRequestBlocking(o => o.AllowOnlyNetherlands())
            .BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<RequestBlockingOptions>>().Value;

        Assert.Equal(["NL"], options.AllowedCountries);
    }

    [Fact]
    public void ConfigurationOverloadBindsTheDefaultSection()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SafeWebCore:RequestBlocking:BlockedCountries:0"] = "US",
                ["SafeWebCore:RequestBlocking:StatusCode"] = "404",
                ["SafeWebCore:RequestBlocking:AutoBan:Enabled"] = "true",
                ["SafeWebCore:RequestBlocking:AutoBan:Threshold"] = "5"
            })
            .Build();

        using var provider = new ServiceCollection()
            .AddSafeWebCoreRequestBlocking(configuration)
            .BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<RequestBlockingOptions>>().Value;

        Assert.Equal(["US"], options.BlockedCountries);
        Assert.Equal(404, options.StatusCode);
        Assert.True(options.AutoBan.Enabled);
        Assert.Equal(5, options.AutoBan.Threshold);
    }

    [Fact]
    public void CustomSinkIsAddedNextToTheDefaultSink()
    {
        using var provider = new ServiceCollection()
            .AddLogging()
            .AddSafeWebCoreRequestBlocking()
            .AddBlockedRequestSink<CapturingSink>()
            .BuildServiceProvider();

        var sinks = provider.GetServices<IBlockedRequestSink>().ToArray();

        Assert.Equal(2, sinks.Length);
        Assert.Contains(sinks, sink => sink is CapturingSink);
    }

    [Fact]
    public void CountryResolverCanBeReplaced()
    {
        using var provider = new ServiceCollection()
            .AddSafeWebCoreRequestBlocking()
            .AddSafeWebCoreRequestBlockingCountryResolver<FixedCountryResolver>()
            .BuildServiceProvider();

        Assert.IsType<FixedCountryResolver>(provider.GetRequiredService<IClientCountryResolver>());
    }

    [Fact]
    public void RegistrationOverloadsAreGuarded()
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => RequestBlockingServiceCollectionExtensions.AddSafeWebCoreRequestBlocking(null!));
        Assert.Throws<ArgumentNullException>(() => services.AddSafeWebCoreRequestBlocking((IConfiguration)null!));
        Assert.Throws<ArgumentNullException>(() => services.AddSafeWebCoreRequestBlocking((Action<RequestBlockingOptions>)null!));
        Assert.Throws<ArgumentException>(() => services.AddSafeWebCoreRequestBlocking(new ConfigurationBuilder().Build(), " "));
        Assert.Throws<ArgumentNullException>(() => RequestBlockingServiceCollectionExtensions.AddBlockedRequestSink<CapturingSink>(null!));
        Assert.Throws<ArgumentNullException>(() => RequestBlockingServiceCollectionExtensions.AddSafeWebCoreRequestBlockingCountryResolver<FixedCountryResolver>(null!));
    }
}
