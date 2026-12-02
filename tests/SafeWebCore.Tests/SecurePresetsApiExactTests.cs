using SafeWebCore.Presets;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins the exact header values of the API, API-minimal and OWASP API presets.
/// </summary>
public sealed class SecurePresetsApiExactTests
{
    [Fact]
    public void ApiPresetValuesAreExact()
    {
        var options = SecurePresets.Api();

        Assert.False(options.EnableCsp);
        Assert.False(options.UseCspReportOnly);
        Assert.Equal("no-referrer", options.ReferrerPolicyValue);
        Assert.Equal("DENY", options.XFrameOptionsValue);
        Assert.Equal("max-age=63072000; includeSubDomains; preload", options.HstsValue);
    }

    [Fact]
    public void ApiMinimalPresetValuesAreExact()
    {
        var options = SecurePresets.ApiMinimal();

        Assert.Equal("max-age=63072000; includeSubDomains; preload", options.HstsValue);
        Assert.Equal("nosniff", options.XContentTypeOptionsValue);
        Assert.Equal("no-referrer", options.ReferrerPolicyValue);
        Assert.False(options.EnableXFrameOptions);
        Assert.False(options.EnablePermissionsPolicy);
        Assert.False(options.EnableCsp);
        Assert.True(options.RemoveServerHeader);
        Assert.True(options.RemoveXPoweredBy);
    }

    [Fact]
    public void OwaspApiPresetValuesAreExact()
    {
        var options = SecurePresets.OwaspApi();

        Assert.Equal("max-age=63072000; includeSubDomains; preload", options.HstsValue);
        Assert.Equal("nosniff", options.XContentTypeOptionsValue);
        Assert.Equal("no-referrer", options.ReferrerPolicyValue);
        Assert.Equal("none", options.XPermittedCrossDomainPoliciesValue);
        Assert.Equal("off", options.XDnsPrefetchControlValue);
        Assert.False(options.EnableCsp);
        Assert.True(options.EnableXPermittedCrossDomainPolicies);
        Assert.True(options.EnableXDnsPrefetchControl);
    }
}
