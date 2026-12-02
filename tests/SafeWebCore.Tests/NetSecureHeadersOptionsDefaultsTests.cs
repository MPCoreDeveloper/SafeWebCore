using SafeWebCore.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins every documented default of <see cref="NetSecureHeadersOptions"/>, so a changed default fails a test instead
/// of silently altering the out-of-the-box security posture.
/// </summary>
public sealed class NetSecureHeadersOptionsDefaultsTests
{
    private readonly NetSecureHeadersOptions _options = new();

    [Fact]
    public void DefaultsAreDocumented()
    {
        Assert.True(_options.EnableHsts);
        Assert.Equal("max-age=31536000; includeSubDomains; preload", _options.HstsValue);

        Assert.True(_options.EnableXFrameOptions);
        Assert.Equal("DENY", _options.XFrameOptionsValue);

        Assert.True(_options.EnableXContentTypeOptions);
        Assert.Equal("nosniff", _options.XContentTypeOptionsValue);

        Assert.True(_options.EnableReferrerPolicy);
        Assert.Equal("strict-origin-when-cross-origin", _options.ReferrerPolicyValue);

        Assert.True(_options.EnablePermissionsPolicy);
        Assert.Equal("camera=(), microphone=(), geolocation=()", _options.PermissionsPolicyValue);

        Assert.True(_options.EnableCoep);
        Assert.Equal("require-corp", _options.CoepValue);
        Assert.True(_options.EnableCoop);
        Assert.Equal("same-origin", _options.CoopValue);
        Assert.True(_options.EnableCorp);
        Assert.Equal("same-origin", _options.CorpValue);

        Assert.True(_options.EnableXDnsPrefetchControl);
        Assert.Equal("off", _options.XDnsPrefetchControlValue);
        Assert.True(_options.EnableXPermittedCrossDomainPolicies);
        Assert.Equal("none", _options.XPermittedCrossDomainPoliciesValue);

        Assert.False(_options.EnableOriginAgentCluster);
        Assert.Equal("?1", _options.OriginAgentClusterValue);
        Assert.False(_options.EnableXRobotsTag);
        Assert.Equal("noindex, nofollow", _options.XRobotsTagValue);
        Assert.False(_options.EnableClearSiteData);
        Assert.Equal("\"cache\", \"cookies\", \"storage\"", _options.ClearSiteDataValue);

        Assert.True(_options.RemoveServerHeader);
        Assert.False(_options.RemoveXPoweredBy);

        Assert.False(_options.EnableNel);
        Assert.Equal(string.Empty, _options.NelValue);

        Assert.True(_options.EnableCsp);
        Assert.False(_options.UseCspReportOnly);
        Assert.NotNull(_options.Csp);

        Assert.Empty(_options.PathPolicies);
        Assert.Empty(_options.AdditionalHeaders);
        Assert.Empty(_options.ReportingEndpoints);
        Assert.Empty(_options.CustomPolicies);
    }
}
