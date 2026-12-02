using SafeWebCore.Options;
using SafeWebCore.Presets;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins the exact header values of the Strict A+ preset, so a changed default (or a dropped assignment that falls
/// back to a looser <see cref="CspOptions"/> default) fails a test instead of silently weakening the posture.
/// </summary>
public sealed class SecurePresetsStrictAPlusExactTests
{
    private readonly NetSecureHeadersOptions _options = SecurePresets.StrictAPlus();

    [Fact]
    public void HeaderValuesAreExact()
    {
        Assert.Equal("max-age=63072000; includeSubDomains; preload", _options.HstsValue);
        Assert.Equal("DENY", _options.XFrameOptionsValue);
        Assert.Equal("nosniff", _options.XContentTypeOptionsValue);
        Assert.Equal("no-referrer", _options.ReferrerPolicyValue);
        Assert.Equal("require-corp", _options.CoepValue);
        Assert.Equal("same-origin", _options.CoopValue);
        Assert.Equal("same-origin", _options.CorpValue);
        Assert.Equal("off", _options.XDnsPrefetchControlValue);
        Assert.Equal("none", _options.XPermittedCrossDomainPoliciesValue);
        Assert.True(_options.RemoveServerHeader);
        Assert.True(_options.RemoveXPoweredBy);
    }

    [Fact]
    public void PermissionsPolicyIsExact()
    {
        string[] expected =
        [
            "accelerometer=()", "autoplay=()", "camera=()", "clipboard-read=()", "clipboard-write=()",
            "display-capture=()", "encrypted-media=()", "fullscreen=()", "geolocation=()", "gyroscope=()",
            "hid=()", "idle-detection=()", "local-fonts=()", "magnetometer=()", "microphone=()", "midi=()",
            "payment=()", "picture-in-picture=()", "publickey-credentials-get=()", "screen-wake-lock=()",
            "serial=()", "usb=()", "web-share=()", "xr-spatial-tracking=()",
        ];

        Assert.Equal(string.Join(", ", expected), _options.PermissionsPolicyValue);
    }

    [Fact]
    public void CspDirectivesAreExact()
    {
        var csp = _options.Csp;

        Assert.Equal("'none'", csp.DefaultSrc);
        Assert.Equal("'nonce-{nonce}' 'strict-dynamic'", csp.ScriptSrc);
        Assert.Equal(string.Empty, csp.ScriptSrcElem);
        Assert.Equal(string.Empty, csp.ScriptSrcAttr);
        Assert.Equal("'nonce-{nonce}'", csp.StyleSrc);
        Assert.Equal(string.Empty, csp.StyleSrcElem);
        Assert.Equal(string.Empty, csp.StyleSrcAttr);
        Assert.Equal("'self'", csp.ImgSrc);
        Assert.Equal("'self'", csp.FontSrc);
        Assert.Equal("'self'", csp.ConnectSrc);
        Assert.Equal(string.Empty, csp.MediaSrc);
        Assert.Equal("'none'", csp.ObjectSrc);
        Assert.Equal("'none'", csp.ChildSrc);
        Assert.Equal("'self'", csp.WorkerSrc);
        Assert.Equal("'self'", csp.ManifestSrc);
        Assert.Equal(string.Empty, csp.FencedFrameSrc);
        Assert.Equal("'none'", csp.BaseUri);
        Assert.Equal(string.Empty, csp.Sandbox);
        Assert.Equal("'self'", csp.FormAction);
        Assert.Equal("'none'", csp.FrameAncestors);
        Assert.Equal("'script'", csp.RequireTrustedTypesFor);
        Assert.Equal("'none'", csp.TrustedTypes);
        Assert.Equal(string.Empty, csp.ReportTo);
        Assert.True(csp.EnableUpgradeInsecureRequests);
    }
}
