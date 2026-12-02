using SafeWebCore.Presets;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins the exact CSP directives of the SPA, reverse-proxy, Swagger and NSwag presets.
/// </summary>
public sealed class SecurePresetsCspProxyAndDocsExactTests
{
    [Fact]
    public void SpaReverseProxyDirectivesAreExact()
    {
        var options = SecurePresets.SpaReverseProxy();
        var csp = options.Csp;

        Assert.Equal("strict-origin-when-cross-origin", options.ReferrerPolicyValue);
        Assert.Equal("'self' 'nonce-{nonce}' 'strict-dynamic' https:", csp.ScriptSrc);
        Assert.Equal("'self' 'nonce-{nonce}'", csp.StyleSrc);
        Assert.Equal("'self' https: data: blob:", csp.ImgSrc);
        Assert.Equal("'self' https: data:", csp.FontSrc);
        Assert.Equal("'self' https: wss:", csp.ConnectSrc);
        Assert.Equal("'self' https: blob:", csp.MediaSrc);
        Assert.Equal("'self' blob:", csp.WorkerSrc);
        Assert.Equal("'none'", csp.ObjectSrc);
        Assert.Equal("'none'", csp.BaseUri);
        Assert.Equal("'self'", csp.FormAction);
        Assert.Equal("'none'", csp.FrameAncestors);
        Assert.True(csp.EnableUpgradeInsecureRequests);
    }

    [Fact]
    public void ReverseProxyDirectivesAreExact()
    {
        var options = SecurePresets.ReverseProxy();
        var csp = options.Csp;

        Assert.Equal("strict-origin-when-cross-origin", options.ReferrerPolicyValue);
        Assert.Equal("'self' 'nonce-{nonce}' 'strict-dynamic' https:", csp.ScriptSrc);
        Assert.Equal("'self' 'nonce-{nonce}'", csp.StyleSrc);
        Assert.Equal("'self' https: data:", csp.ImgSrc);
        Assert.Equal("'self' https:", csp.FontSrc);
        Assert.Equal("'self' https: wss:", csp.ConnectSrc);
        Assert.Equal("'self' https:", csp.MediaSrc);
        Assert.Equal("'self'", csp.WorkerSrc);
        Assert.Equal("'none'", csp.ObjectSrc);
        Assert.Equal("'none'", csp.BaseUri);
        Assert.Equal("'self'", csp.FormAction);
        Assert.Equal("'none'", csp.FrameAncestors);
        Assert.True(csp.EnableUpgradeInsecureRequests);
    }

    [Fact]
    public void SwaggerDirectivesAreExact()
    {
        var options = SecurePresets.Swagger();
        var csp = options.Csp;

        Assert.Equal("strict-origin-when-cross-origin", options.ReferrerPolicyValue);
        Assert.Equal("'self' 'nonce-{nonce}' 'strict-dynamic' https://cdn.jsdelivr.net", csp.ScriptSrc);
        Assert.Equal("'self' 'unsafe-inline' https://cdn.jsdelivr.net", csp.StyleSrc);
        Assert.Equal("'self' data: https:", csp.ImgSrc);
        Assert.Equal("'self' https://cdn.jsdelivr.net", csp.FontSrc);
        Assert.Equal("'self' https: wss:", csp.ConnectSrc);
        Assert.Equal("'self' blob:", csp.WorkerSrc);
        Assert.Equal("'none'", csp.ObjectSrc);
        Assert.Equal("'none'", csp.BaseUri);
        Assert.Equal("'self'", csp.FormAction);
        Assert.Equal("'none'", csp.FrameAncestors);
        Assert.True(csp.EnableUpgradeInsecureRequests);
    }

    [Fact]
    public void NSwagDirectivesAreExact()
    {
        var options = SecurePresets.NSwag();
        var csp = options.Csp;

        Assert.Equal("strict-origin-when-cross-origin", options.ReferrerPolicyValue);
        Assert.Equal("'self' 'nonce-{nonce}' 'strict-dynamic' https://unpkg.com", csp.ScriptSrc);
        Assert.Equal("'self' 'nonce-{nonce}' https://unpkg.com", csp.StyleSrc);
        Assert.Equal("'self' data: https:", csp.ImgSrc);
        Assert.Equal("'self' https://unpkg.com", csp.FontSrc);
        Assert.Equal("'self' https:", csp.ConnectSrc);
        Assert.Equal("'self' blob:", csp.WorkerSrc);
        Assert.Equal("'none'", csp.ObjectSrc);
        Assert.Equal("'none'", csp.BaseUri);
        Assert.Equal("'self'", csp.FormAction);
        Assert.Equal("'none'", csp.FrameAncestors);
        Assert.True(csp.EnableUpgradeInsecureRequests);
    }
}
