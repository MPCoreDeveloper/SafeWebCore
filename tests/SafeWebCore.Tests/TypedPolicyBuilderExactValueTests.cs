using SafeWebCore.Builder;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins the exact string each typed <see cref="ReferrerPolicyBuilder"/> and
/// <see cref="CrossOriginPolicyBuilder"/> method produces, including the defaults.
/// </summary>
public sealed class TypedPolicyBuilderExactValueTests
{
    [Fact]
    public void ReferrerPolicyDefaultsToStrictOriginWhenCrossOrigin()
    {
        Assert.Equal("strict-origin-when-cross-origin", new ReferrerPolicyBuilder().Build());
    }

    [Fact]
    public void EachReferrerMethodSetsItsValue()
    {
        Assert.Equal("no-referrer", new ReferrerPolicyBuilder().NoReferrer().Build());
        Assert.Equal("no-referrer-when-downgrade", new ReferrerPolicyBuilder().NoReferrerWhenDowngrade().Build());
        Assert.Equal("origin", new ReferrerPolicyBuilder().Origin().Build());
        Assert.Equal("origin-when-cross-origin", new ReferrerPolicyBuilder().OriginWhenCrossOrigin().Build());
        Assert.Equal("same-origin", new ReferrerPolicyBuilder().SameOrigin().Build());
        Assert.Equal("strict-origin", new ReferrerPolicyBuilder().StrictOrigin().Build());
        Assert.Equal("strict-origin-when-cross-origin", new ReferrerPolicyBuilder().StrictOriginWhenCrossOrigin().Build());
        Assert.Equal("unsafe-url", new ReferrerPolicyBuilder().UnsafeUrl().Build());
    }

    [Fact]
    public void CrossOriginPolicyDefaultsAreStrict()
    {
        var values = new CrossOriginPolicyBuilder().Build();

        Assert.Equal("require-corp", values.Coep);
        Assert.Equal("same-origin", values.Coop);
        Assert.Equal("same-origin", values.Corp);
    }

    [Fact]
    public void EachCrossOriginMethodSetsItsValue()
    {
        Assert.Equal("credentialless", new CrossOriginPolicyBuilder().CoepCredentialless().Build().Coep);
        Assert.Equal("require-corp", new CrossOriginPolicyBuilder().CoepCredentialless().CoepRequireCorp().Build().Coep);
        Assert.Equal("unsafe-none", new CrossOriginPolicyBuilder().CoopUnsafeNone().Build().Coop);
        Assert.Equal("same-origin", new CrossOriginPolicyBuilder().CoopUnsafeNone().CoopSameOrigin().Build().Coop);
        Assert.Equal("same-origin-allow-popups", new CrossOriginPolicyBuilder().CoopSameOriginAllowPopups().Build().Coop);
        Assert.Equal("same-origin", new CrossOriginPolicyBuilder().CorpCrossOrigin().CorpSameOrigin().Build().Corp);
        Assert.Equal("same-site", new CrossOriginPolicyBuilder().CorpSameSite().Build().Corp);
        Assert.Equal("cross-origin", new CrossOriginPolicyBuilder().CorpCrossOrigin().Build().Corp);
    }
}
