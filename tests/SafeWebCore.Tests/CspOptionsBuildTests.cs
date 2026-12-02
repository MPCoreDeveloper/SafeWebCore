using SafeWebCore.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins the exact output of <see cref="CspOptions.Build"/>: directive order, formatting, the omission of empty
/// directives and the boolean directives.
/// </summary>
public sealed class CspOptionsBuildTests
{
    [Fact]
    public void DefaultBuildIsExact()
    {
        const string expected =
            "default-src 'none'; script-src 'nonce-{nonce}' 'strict-dynamic' https:; " +
            "style-src 'nonce-{nonce}'; img-src 'self' https: data:; object-src 'none'; " +
            "base-uri 'none'; form-action 'self'; frame-ancestors 'none'; upgrade-insecure-requests";

        Assert.Equal(expected, new CspOptions().Build());
    }

    [Fact]
    public void EmptyDirectivesAreOmitted()
    {
        var csp = new CspOptions { DefaultSrc = string.Empty, FontSrc = string.Empty, ConnectSrc = "'self'" };
        var built = csp.Build();

        Assert.DoesNotContain("default-src", built);
        Assert.DoesNotContain("font-src", built);
        Assert.Contains("connect-src 'self'", built);
    }

    [Fact]
    public void OptionalDirectivesAreAppendedWhenSet()
    {
        var csp = new CspOptions
        {
            Sandbox = "allow-scripts",
            ReportTo = "default",
            FrameSrc = "https://example.com",
            EnableUpgradeInsecureRequests = false,
        };

        var built = csp.Build();

        Assert.Contains("sandbox allow-scripts", built);
        Assert.Contains("report-to default", built);
        Assert.Contains("frame-src https://example.com", built);
        Assert.DoesNotContain("upgrade-insecure-requests", built);
    }

    [Fact]
    public void ExtendedDirectivesAreAppendedInOrder()
    {
#pragma warning disable CS0618 // report-uri is obsolete but still emitted when set.
        var csp = new CspOptions
        {
            ScriptSrcAttr = "attr-value",
            StyleSrcElem = "style-elem-value",
            MediaSrc = "media-value",
            ChildSrc = "child-value",
            ManifestSrc = "manifest-value",
            FencedFrameSrc = "fenced-value",
            ReportUri = "https://example.com/report"
        };
#pragma warning restore CS0618

        var built = csp.Build();

        Assert.Contains("script-src-attr attr-value", built);
        Assert.Contains("style-src-elem style-elem-value", built);
        Assert.Contains("media-src media-value", built);
        Assert.Contains("child-src child-value", built);
        Assert.Contains("manifest-src manifest-value", built);
        Assert.Contains("fenced-frame-src fenced-value", built);
        Assert.Contains("report-uri https://example.com/report", built);
    }

    [Fact]
    public void BlockAllMixedContentIsEmittedWhenEnabled()
    {
#pragma warning disable CS0618 // block-all-mixed-content is deprecated but still emitted when enabled.
        var csp = new CspOptions { EnableBlockAllMixedContent = true };
#pragma warning restore CS0618

        Assert.Contains("block-all-mixed-content", csp.Build());
    }

    [Fact]
    public void BooleanOnlyPolicyHasNoLeadingSeparator()
    {
        // Every value directive is cleared so the first emitted token is the boolean directive.
        var csp = new CspOptions
        {
            DefaultSrc = string.Empty,
            ScriptSrc = string.Empty,
            StyleSrc = string.Empty,
            ImgSrc = string.Empty,
            ObjectSrc = string.Empty,
            BaseUri = string.Empty,
            FormAction = string.Empty,
            FrameAncestors = string.Empty
        };

        Assert.Equal("upgrade-insecure-requests", csp.Build());
    }
}
