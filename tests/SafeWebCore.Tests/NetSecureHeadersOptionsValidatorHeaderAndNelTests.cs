using Microsoft.Extensions.Options;
using SafeWebCore.Infrastructure;
using SafeWebCore.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Direct unit tests for the additional-header, reporting-endpoint and NEL rules of
/// <see cref="NetSecureHeadersOptionsValidator"/>.
/// </summary>
public sealed class NetSecureHeadersOptionsValidatorHeaderAndNelTests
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
    public void BlankAdditionalHeaderNameFails()
    {
        var options = new NetSecureHeadersOptions();
        options.AdditionalHeaders.Add(new AdditionalHeaderOptions { Name = "  ", Value = "value" });

        AssertFailsContaining(options, "Additional header name must not be null, empty, or whitespace");
    }

    [Fact]
    public void BlankAdditionalHeaderValueFails()
    {
        var options = new NetSecureHeadersOptions();
        options.AdditionalHeaders.Add(new AdditionalHeaderOptions { Name = "Document-Policy", Value = "  " });

        AssertFailsContaining(options, "value must not be null, empty, or whitespace");
    }

    [Fact]
    public void LibraryOwnedAdditionalHeaderFails()
    {
        var options = new NetSecureHeadersOptions();
        options.AdditionalHeaders.Add(new AdditionalHeaderOptions { Name = "X-Frame-Options", Value = "SAMEORIGIN" });

        AssertFailsContaining(options, "names a header SafeWebCore owns");
    }

    [Fact]
    public void DuplicateAdditionalHeaderFails()
    {
        var options = new NetSecureHeadersOptions();
        options.AdditionalHeaders.Add(new AdditionalHeaderOptions { Name = "Document-Policy", Value = "a" });
        options.AdditionalHeaders.Add(new AdditionalHeaderOptions { Name = "document-policy", Value = "b" });

        AssertFailsContaining(options, "Duplicate additional header 'document-policy' is not allowed");
    }

    [Fact]
    public void BlankReportingGroupFails()
    {
        var options = new NetSecureHeadersOptions();
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "  ", Url = "https://reports.example.com/csp" });

        AssertFailsContaining(options, "Reporting endpoint group must not be null, empty, or whitespace");
    }

    [Fact]
    public void BlankReportingUrlFails()
    {
        var options = new NetSecureHeadersOptions();
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "default", Url = "  " });

        AssertFailsContaining(options, "URL must not be null, empty, or whitespace");
    }

    [Fact]
    public void NonAbsoluteReportingUrlFails()
    {
        var options = new NetSecureHeadersOptions();
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "default", Url = "/reports" });

        AssertFailsContaining(options, "URL must be absolute");
    }

    [Fact]
    public void NonHttpReportingSchemeFails()
    {
        var options = new NetSecureHeadersOptions();
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "default", Url = "file:///reports" });

        AssertFailsContaining(options, "URL must be absolute");
    }

    [Fact]
    public void DuplicateReportingGroupFails()
    {
        var options = new NetSecureHeadersOptions();
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "default", Url = "https://a.example.com/csp" });
        options.ReportingEndpoints.Add(new ReportingEndpointOptions { Group = "default", Url = "https://b.example.com/csp" });

        AssertFailsContaining(options, "Duplicate reporting endpoint group 'default' is not allowed");
    }

    [Fact]
    public void NelDisabledIgnoresAnInvalidValue()
    {
        Assert.True(Validate(new NetSecureHeadersOptions { EnableNel = false, NelValue = "garbage" }).Succeeded);
    }

    [Fact]
    public void NelEnabledWithEmptyValueFails()
    {
        AssertFailsContaining(
            new NetSecureHeadersOptions { EnableNel = true, NelValue = "  " },
            "EnableNel is true but NelValue is empty");
    }

    [Fact]
    public void NelNonJsonValueFails()
    {
        AssertFailsContaining(
            new NetSecureHeadersOptions { EnableNel = true, NelValue = "not-json" },
            "NelValue must be a JSON object");
    }

    [Fact]
    public void NelMissingReportToFails()
    {
        AssertFailsContaining(
            new NetSecureHeadersOptions { EnableNel = true, NelValue = "{\"max_age\":100}" },
            "missing recommended 'report_to' field");
    }

    [Fact]
    public void NelMissingMaxAgeFails()
    {
        AssertFailsContaining(
            new NetSecureHeadersOptions { EnableNel = true, NelValue = "{\"report_to\":\"default\"}" },
            "missing 'max_age' field");
    }

    [Fact]
    public void NelSingleQuotedFieldsAreAccepted()
    {
        Assert.True(Validate(new NetSecureHeadersOptions
        {
            EnableNel = true,
            NelValue = "{'report_to':'default','max_age':100}",
        }).Succeeded);
    }
}
