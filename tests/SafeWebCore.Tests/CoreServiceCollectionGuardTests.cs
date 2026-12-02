using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SafeWebCore.Abstractions;
using SafeWebCore.Extensions;
using SafeWebCore.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// The argument guards of the core, configuration, environment and event-sink registration overloads, plus the
/// production rollout rule.
/// </summary>
public sealed class CoreServiceCollectionGuardTests
{
    [Fact]
    public void ConfigureOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddNetSecureHeaders((Action<NetSecureHeadersOptions>)(_ => { }));
        });
    }

    [Fact]
    public void ConfigureOverloadRejectsNullConfigure()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ServiceCollection().AddNetSecureHeaders((Action<NetSecureHeadersOptions>)null!);
        });
    }

    [Fact]
    public void ConfigurationOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddNetSecureHeadersFromConfiguration(new ConfigurationBuilder().Build());
        });
    }

    [Fact]
    public void ConfigurationOverloadRejectsNullConfiguration()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ServiceCollection().AddNetSecureHeadersFromConfiguration((IConfiguration)null!);
        });
    }

    [Fact]
    public void ConfigurationOverloadRejectsBlankSectionName()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _ = new ServiceCollection().AddNetSecureHeadersFromConfiguration(new ConfigurationBuilder().Build(), "  ");
        });
    }

    [Fact]
    public void SectionOverloadRejectsNullSection()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ServiceCollection().AddNetSecureHeadersFromConfiguration((IConfigurationSection)null!);
        });
    }

    [Fact]
    public void EnvironmentOverloadRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddNetSecureHeadersForEnvironment(new FakeEnvironment(Environments.Staging));
        });
    }

    [Fact]
    public void EnvironmentOverloadRejectsNullEnvironment()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ServiceCollection().AddNetSecureHeadersForEnvironment((IHostEnvironment)null!);
        });
    }

    [Fact]
    public void StrictAPlusEnvironmentOverloadRejectsNullEnvironment()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new ServiceCollection().AddNetSecureHeadersStrictAPlusForEnvironment((IHostEnvironment)null!);
        });
    }

    [Fact]
    public void SecurityEventSinkRegistrationRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = ((IServiceCollection)null!).AddSafeWebCoreSecurityEventSink<DummyEventSink>();
        });
    }

    [Fact]
    public void ProductionEnvironmentKeepsEnforceMode()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddNetSecureHeadersForEnvironment(new FakeEnvironment(Environments.Production));

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<NetSecureHeadersOptions>>().Value;

        Assert.True(options.EnableCsp);
        Assert.False(options.UseCspReportOnly);
    }

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "SafeWebCore.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class DummyEventSink : ISecurityEventSink
    {
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
