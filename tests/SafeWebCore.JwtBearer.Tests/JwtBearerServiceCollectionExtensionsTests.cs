using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SafeWebCore.JwtBearer;
using SafeWebCore.JwtBearer.Extensions;

namespace SafeWebCore.JwtBearer.Tests;

/// <summary>
/// Registration tests for <see cref="JwtAuthorityValidationExtensions"/>: the argument guards, the idempotent
/// guard registration, the hardening options wiring and the secure fail-fast default.
/// </summary>
public sealed class JwtBearerServiceCollectionExtensionsTests
{
    [Fact]
    public void AddJwtBearerAuthorityValidationRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddJwtBearerAuthorityValidation());
    }

    [Fact]
    public void AddJwtBearerAuthorityValidationRegistersGuardAndHostedServiceOnce()
    {
        var services = new ServiceCollection();

        services.AddJwtBearerAuthorityValidation();
        services.AddJwtBearerAuthorityValidation();

        Assert.Equal(1, services.Count(d => d.ServiceType == typeof(JwtAuthorityValidationGuard)));
        Assert.Equal(1, services.Count(d => d.ServiceType == typeof(IHostedService)));
    }

    [Fact]
    public void AddJwtBearerAuthorityValidationAppliesConfiguration()
    {
        var services = new ServiceCollection();
        services.AddJwtBearerAuthorityValidation(o => o.FailFast = true);

        using var provider = services.BuildServiceProvider();

        Assert.True(provider.GetRequiredService<IOptions<JwtAuthorityValidationOptions>>().Value.FailFast);
    }

    [Fact]
    public void AddJwtBearerHardeningRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddJwtBearerHardening());
    }

    [Fact]
    public void AddJwtBearerHardeningRegistersOptionsPostConfigureAndFailFastDefault()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJwtBearerHardening(configure: h => h.MaximumTokenLifetime = TimeSpan.FromHours(2));

        using var provider = services.BuildServiceProvider();

        Assert.Equal(TimeSpan.FromHours(2), provider.GetRequiredService<IOptions<JwtBearerHardeningOptions>>().Value.MaximumTokenLifetime);
        Assert.True(provider.GetRequiredService<IOptions<JwtAuthorityValidationOptions>>().Value.FailFast);
        Assert.Contains(
            provider.GetServices<IPostConfigureOptions<JwtBearerOptions>>(),
            postConfigure => postConfigure is JwtBearerLoggingConfigurationPostConfigure);
    }

    [Fact]
    public void AddJwtBearerHardeningAppliesRulesToTheNamedScheme()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJwtBearerHardening("Custom", h =>
        {
            h.RequireJwtId = true;
            h.AllowedAlgorithms.Add("RS256");
        });

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get("Custom");

        Assert.NotNull(options.TokenValidationParameters.ValidAlgorithms);
        Assert.Equal("RS256", Assert.Single(options.TokenValidationParameters.ValidAlgorithms));
    }

    [Fact]
    public void AddSafeWebCoreJwtBearerAppliesGuardConfiguration()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSafeWebCoreJwtBearer(
            jwt => jwt.Authority = "https://login.example.com/tenant/v2.0",
            configureGuard: guard => guard.FailFast = false);

        using var provider = services.BuildServiceProvider();

        Assert.False(provider.GetRequiredService<IOptions<JwtAuthorityValidationOptions>>().Value.FailFast);
    }

    [Fact]
    public void AddSafeWebCoreJwtBearerRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddSafeWebCoreJwtBearer(_ => { }));
    }

    [Fact]
    public void AddSafeWebCoreJwtBearerRejectsNullConfigureJwt()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ServiceCollection().AddSafeWebCoreJwtBearer(null!));
    }

    [Fact]
    public void AddSafeWebCoreJwtBearerRegistersSchemeHardeningAndGuard()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSafeWebCoreJwtBearer(
            jwt => jwt.Authority = "https://login.example.com/tenant/v2.0",
            hardening => hardening.RequireJwtId = true);

        using var provider = services.BuildServiceProvider();

        Assert.True(provider.GetRequiredService<IOptions<JwtBearerHardeningOptions>>().Value.RequireJwtId);
        Assert.True(provider.GetRequiredService<IOptions<JwtAuthorityValidationOptions>>().Value.FailFast);

        var options = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
        Assert.Equal("https://login.example.com/tenant/v2.0", options.Authority);
        Assert.True(options.TokenValidationParameters.RequireSignedTokens);
    }
}
