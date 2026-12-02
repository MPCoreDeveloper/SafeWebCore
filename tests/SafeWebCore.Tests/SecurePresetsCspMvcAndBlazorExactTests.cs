using SafeWebCore.Presets;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins the exact CSP directives of the MVC and Blazor presets.
/// </summary>
public sealed class SecurePresetsCspMvcAndBlazorExactTests
{
    [Fact]
    public void MvcDirectivesAreExact()
    {
        var options = SecurePresets.Mvc();
        var csp = options.Csp;

        Assert.Equal("strict-origin-when-cross-origin", options.ReferrerPolicyValue);
        Assert.Equal("'none'", csp.DefaultSrc);
        Assert.Equal("'nonce-{nonce}' 'strict-dynamic' https:", csp.ScriptSrc);
        Assert.Equal("'nonce-{nonce}'", csp.StyleSrc);
        Assert.Equal("'self' https: data:", csp.ImgSrc);
        Assert.Equal("'self' https://fonts.gstatic.com", csp.FontSrc);
        Assert.Equal("'self'", csp.ConnectSrc);
        Assert.Equal("'none'", csp.ObjectSrc);
        Assert.Equal("'self'", csp.WorkerSrc);
        Assert.Equal("'self'", csp.ManifestSrc);
        Assert.Equal("'none'", csp.BaseUri);
        Assert.Equal("'self'", csp.FormAction);
        Assert.Equal("'none'", csp.FrameAncestors);
        Assert.Equal("'script'", csp.RequireTrustedTypesFor);
        Assert.Equal("'none'", csp.TrustedTypes);
        Assert.True(csp.EnableUpgradeInsecureRequests);
    }

    [Fact]
    public void BlazorDirectivesAreExact()
    {
        var options = SecurePresets.Blazor();
        var csp = options.Csp;

        Assert.Equal("strict-origin-when-cross-origin", options.ReferrerPolicyValue);
        Assert.Equal("'none'", csp.DefaultSrc);
        Assert.Equal("'self' 'nonce-{nonce}' 'strict-dynamic' https:", csp.ScriptSrc);
        Assert.Equal("'self' 'nonce-{nonce}'", csp.StyleSrc);
        Assert.Equal("'self' https: data:", csp.ImgSrc);
        Assert.Equal("'self' https://fonts.gstatic.com data:", csp.FontSrc);
        Assert.Equal("'self' wss: ws:", csp.ConnectSrc);
        Assert.Equal("'self' blob:", csp.MediaSrc);
        Assert.Equal("'self' blob:", csp.WorkerSrc);
        Assert.Equal("'self'", csp.ManifestSrc);
        Assert.Equal("'none'", csp.ObjectSrc);
        Assert.Equal("'none'", csp.BaseUri);
        Assert.Equal("'self'", csp.FormAction);
        Assert.Equal("'none'", csp.FrameAncestors);
        Assert.Equal("'script'", csp.RequireTrustedTypesFor);
        Assert.Equal("'none'", csp.TrustedTypes);
        Assert.True(csp.EnableUpgradeInsecureRequests);
    }

    [Fact]
    public void BlazorWebSocketConnectSrcIsExact()
    {
        Assert.Equal("'self' wss: ws:", SecurePresets.BlazorWebSocket().Csp.ConnectSrc);
    }
}
