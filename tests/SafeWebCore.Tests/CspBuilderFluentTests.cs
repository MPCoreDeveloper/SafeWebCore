using SafeWebCore.Builder;
using SafeWebCore.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Exercises every <see cref="CspBuilder"/> directive method so the fluent surface stays fully covered and
/// each setter keeps mapping to the right <see cref="CspOptions"/> property.
/// </summary>
public sealed class CspBuilderFluentTests
{
    [Fact]
    public void EveryDirectiveMethodMapsToItsProperty()
    {
        var csp = new CspBuilder()
            .DefaultSrc("default-value")
            .ScriptSrc("script-value")
            .ScriptSrcElem("script-elem-value")
            .ScriptSrcAttr("script-attr-value")
            .StyleSrc("style-value")
            .StyleSrcElem("style-elem-value")
            .StyleSrcAttr("style-attr-value")
            .ImgSrc("img-value")
            .FontSrc("font-value")
            .ConnectSrc("connect-value")
            .MediaSrc("media-value")
            .ObjectSrc("object-value")
            .ChildSrc("child-value")
            .FrameSrc("frame-value")
            .WorkerSrc("worker-value")
            .ManifestSrc("manifest-value")
            .FencedFrameSrc("fenced-value")
            .BaseUri("base-value")
            .Sandbox("sandbox-value")
            .FormAction("form-value")
            .FrameAncestors("ancestors-value")
            .RequireTrustedTypesFor("'script'")
            .TrustedTypes("trusted-value")
            .UpgradeInsecureRequests(enable: false)
            .ReportTo("report-group")
            .Build();

        Assert.Equal("default-value", csp.DefaultSrc);
        Assert.Equal("script-value", csp.ScriptSrc);
        Assert.Equal("script-elem-value", csp.ScriptSrcElem);
        Assert.Equal("script-attr-value", csp.ScriptSrcAttr);
        Assert.Equal("style-value", csp.StyleSrc);
        Assert.Equal("style-elem-value", csp.StyleSrcElem);
        Assert.Equal("style-attr-value", csp.StyleSrcAttr);
        Assert.Equal("img-value", csp.ImgSrc);
        Assert.Equal("font-value", csp.FontSrc);
        Assert.Equal("connect-value", csp.ConnectSrc);
        Assert.Equal("media-value", csp.MediaSrc);
        Assert.Equal("object-value", csp.ObjectSrc);
        Assert.Equal("child-value", csp.ChildSrc);
        Assert.Equal("frame-value", csp.FrameSrc);
        Assert.Equal("worker-value", csp.WorkerSrc);
        Assert.Equal("manifest-value", csp.ManifestSrc);
        Assert.Equal("fenced-value", csp.FencedFrameSrc);
        Assert.Equal("base-value", csp.BaseUri);
        Assert.Equal("sandbox-value", csp.Sandbox);
        Assert.Equal("form-value", csp.FormAction);
        Assert.Equal("ancestors-value", csp.FrameAncestors);
        Assert.Equal("'script'", csp.RequireTrustedTypesFor);
        Assert.Equal("trusted-value", csp.TrustedTypes);
        Assert.Equal("report-group", csp.ReportTo);
        Assert.False(csp.EnableUpgradeInsecureRequests);
    }

    [Fact]
    public void UpgradeInsecureRequestsDefaultsToEnabled()
    {
        var csp = new CspBuilder().UpgradeInsecureRequests().Build();

        Assert.True(csp.EnableUpgradeInsecureRequests);
    }
}
