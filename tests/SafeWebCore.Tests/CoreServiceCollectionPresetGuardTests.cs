using Microsoft.Extensions.DependencyInjection;
using SafeWebCore.Extensions;

namespace SafeWebCore.Tests;

/// <summary>
/// The null-services guards of every preset registration helper.
/// </summary>
public sealed class CoreServiceCollectionPresetGuardTests
{
    [Fact]
    public void StrictAPlusRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersStrictAPlus(); });
    }

    [Fact]
    public void ApiPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersApiPreset(); });
    }

    [Fact]
    public void MvcPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersMvcPreset(); });
    }

    [Fact]
    public void BlazorPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersBlazorPreset(); });
    }

    [Fact]
    public void BlazorWebSocketPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersBlazorWebSocketPreset(); });
    }

    [Fact]
    public void SpaReverseProxyPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersSpaReverseProxyPreset(); });
    }

    [Fact]
    public void SwaggerPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersSwagger(); });
    }

    [Fact]
    public void ReverseProxyPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersReverseProxyPreset(); });
    }

    [Fact]
    public void OwaspApiPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersOwaspApiPreset(); });
    }

    [Fact]
    public void NSwagPresetRejectsNullServices()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = ((IServiceCollection)null!).AddNetSecureHeadersNSwagPreset(); });
    }
}
