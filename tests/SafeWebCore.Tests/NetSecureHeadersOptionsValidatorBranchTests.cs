using Microsoft.Extensions.Options;
using SafeWebCore.Infrastructure;
using SafeWebCore.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Branch tests for <see cref="NetSecureHeadersOptionsValidator"/>: the <c>continue</c>/<c>return</c> short-circuits
/// and the NEL JSON structural check.
/// </summary>
public sealed class NetSecureHeadersOptionsValidatorBranchTests
{
    [Fact]
    public void BlankPathPrefixesDoNotProduceDuplicateFailures()
    {
        var options = new NetSecureHeadersOptions();
        options.PathPolicies.Add(new PathPolicyOptions { PathPrefix = "  ", Options = new NetSecureHeadersOptions() });
        options.PathPolicies.Add(new PathPolicyOptions { PathPrefix = "  ", Options = new NetSecureHeadersOptions() });

        var result = Validate(options);

        Assert.True(result.Failed);
        Assert.True(HasMessage(result, "must not be null, empty, or whitespace"));
        Assert.False(HasMessage(result, "Duplicate path policy prefix"));
    }

    [Fact]
    public void BlankAdditionalHeaderNamesDoNotProduceDuplicateFailures()
    {
        var options = new NetSecureHeadersOptions();
        options.AdditionalHeaders.Add(new AdditionalHeaderOptions { Name = "  ", Value = "value" });
        options.AdditionalHeaders.Add(new AdditionalHeaderOptions { Name = "  ", Value = "value" });

        var result = Validate(options);

        Assert.True(HasMessage(result, "Additional header name must not be null, empty, or whitespace"));
        Assert.False(HasMessage(result, "Duplicate additional header"));
    }

    [Fact]
    public void BlankReportingEndpointGroupsDoNotProduceDuplicateFailures()
    {
        var options = new NetSecureHeadersOptions();
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "  ", Url = "https://example.com/r" });
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "  ", Url = "https://example.com/r" });

        var result = Validate(options);

        Assert.True(HasMessage(result, "Reporting endpoint group must not be null, empty, or whitespace"));
        Assert.False(HasMessage(result, "Duplicate reporting endpoint group"));
    }

    [Fact]
    public void EmptyNelValueStopsAfterTheEmptyValueFailure()
    {
        var options = new NetSecureHeadersOptions { EnableNel = true, NelValue = string.Empty };

        var result = Validate(options);

        Assert.True(HasMessage(result, "NelValue is empty"));
        Assert.False(HasMessage(result, "must be a JSON object"));
    }

    [Fact]
    public void NonJsonNelValueReportsOnlyTheJsonObjectFailure()
    {
        var options = new NetSecureHeadersOptions { EnableNel = true, NelValue = "not-json" };

        var result = Validate(options);

        Assert.True(HasMessage(result, "must be a JSON object"));
        Assert.False(HasMessage(result, "missing recommended 'report_to'"));
    }

    [Fact]
    public void NelValueMissingClosingBraceIsRejected()
    {
        var options = new NetSecureHeadersOptions
        {
            EnableNel = true,
            NelValue = """{"report_to":"default","max_age":1"""
        };

        Assert.True(HasMessage(Validate(options), "must be a JSON object"));
    }

    private static ValidateOptionsResult Validate(NetSecureHeadersOptions options)
        => new NetSecureHeadersOptionsValidator().Validate(name: null, options);

    private static bool HasMessage(ValidateOptionsResult result, string fragment)
        => result.FailureMessage?.Contains(fragment, StringComparison.OrdinalIgnoreCase) == true;
}
