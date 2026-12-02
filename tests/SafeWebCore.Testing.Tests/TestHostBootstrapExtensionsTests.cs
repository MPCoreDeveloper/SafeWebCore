using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SafeWebCore.Testing;

namespace SafeWebCore.Testing.Tests;

/// <summary>
/// Tests for <see cref="TestHostBootstrapExtensions"/>: both bootstrap overloads must produce a working
/// pipeline (Strict A+ by default and the supplied customisation) and serve the probe endpoint.
/// </summary>
public sealed class TestHostBootstrapExtensionsTests
{
    [Fact]
    public async Task DefaultHostServesPageWithStrictAPlusHeaders()
    {
        using var host = TestHostBootstrapExtensions.CreateSafeWebCoreTestHost();
        using var client = host.GetTestClient();

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Equal("Test", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        response.AssertHasSecurityHeaders();
        response.AssertHasCspEnforceMode();
        response.AssertHasNonceInCsp();
    }

    [Fact]
    public async Task DefaultHostAppliesAdditionalServiceConfiguration()
    {
        var configured = false;
        using var host = TestHostBootstrapExtensions.CreateSafeWebCoreTestHost(services =>
        {
            configured = true;
            services.AddSingleton(new Marker("marker"));
        });

        Assert.True(configured);
        Assert.NotNull(host.Services.GetService<Marker>());

        using var client = host.GetTestClient();
        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task CustomOptionsHostHonoursTheConfiguration()
    {
        using var host = TestHostBootstrapExtensions.CreateSafeWebCoreTestHost(options =>
        {
            options.EnableCsp = false;
            options.EnableXFrameOptions = false;
        });
        using var client = host.GetTestClient();

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Equal("Test", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.False(response.Headers.Contains("Content-Security-Policy"));
        Assert.False(response.Headers.Contains("X-Frame-Options"));
        Assert.True(response.Headers.Contains("Strict-Transport-Security"));
    }

    private sealed record Marker(string Name);
}
