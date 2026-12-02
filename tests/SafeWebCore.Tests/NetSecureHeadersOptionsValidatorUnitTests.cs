using Microsoft.Extensions.Options;
using SafeWebCore.Infrastructure;
using SafeWebCore.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Direct unit tests for the CSP- and path-policy rules of <see cref="NetSecureHeadersOptionsValidator"/>.
/// </summary>
public sealed class NetSecureHeadersOptionsValidatorUnitTests
{
    private static ValidateOptionsResult Validate(NetSecureHeadersOptions options)
        => new NetSecureHeadersOptionsValidator().Validate(null, options);

    private static void AssertFailsContaining(NetSecureHeadersOptions options, string fragment)
    {
        var result = Validate(options);
        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains(fragment, StringComparison.Ordinal));
    }

    [Fact]
    public void ValidDefaultsSucceed()
    {
        Assert.True(Validate(new NetSecureHeadersOptions()).Succeeded);
    }

    [Fact]
    public void NullOptionsThrows()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new NetSecureHeadersOptionsValidator().Validate(null, null!);
        });
    }

    [Fact]
    public void CspReportOnlyFailureCarriesTheGlobalScope()
    {
        AssertFailsContaining(
            new NetSecureHeadersOptions { EnableCsp = false, UseCspReportOnly = true },
            "Global policy: UseCspReportOnly requires EnableCsp to be true");
    }

    [Fact]
    public void NullCspWhenEnabledFails()
    {
        AssertFailsContaining(
            new NetSecureHeadersOptions { EnableCsp = true, Csp = null! },
            "Csp configuration must not be null");
    }

    [Fact]
    public void CspReportToIsIgnoredWhenCspIsDisabled()
    {
        // No ReportingEndpoints entry for "x", but the report-to consistency check only runs when CSP is enabled.
        var options = new NetSecureHeadersOptions
        {
            EnableCsp = false,
            Csp = new CspOptions { ReportTo = "x" },
        };

        Assert.True(Validate(options).Succeeded);
    }

    [Fact]
    public void CspReportToWithoutMatchingEndpointFails()
    {
        AssertFailsContaining(
            new NetSecureHeadersOptions { Csp = new CspOptions { ReportTo = "grp" } },
            "no ReportingEndpoints entry with that Group exists");
    }

    [Fact]
    public void CspReportToWithMatchingEndpointSucceeds()
    {
        var options = new NetSecureHeadersOptions { Csp = new CspOptions { ReportTo = "grp" } };
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "grp", Url = "https://reports.example.com/csp" });

        Assert.True(Validate(options).Succeeded);
    }

    [Fact]
    public void BlankPathPrefixFails()
    {
        var options = new NetSecureHeadersOptions();
        options.PathPolicies.Add(new PathPolicyOptions { PathPrefix = "  ", Options = new NetSecureHeadersOptions() });

        AssertFailsContaining(options, "Path policy prefix must not be null, empty, or whitespace");
    }

    [Fact]
    public void DuplicateNormalizedPathPrefixFails()
    {
        var options = new NetSecureHeadersOptions();
        options.PathPolicies.Add(new PathPolicyOptions { PathPrefix = "/api", Options = new NetSecureHeadersOptions() });
        options.PathPolicies.Add(new PathPolicyOptions { PathPrefix = "api", Options = new NetSecureHeadersOptions() });

        AssertFailsContaining(options, "Duplicate path policy prefix '/api' is not allowed");
    }
}
