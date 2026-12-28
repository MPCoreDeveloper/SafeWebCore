using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// Startup validation: a bad rule must fail fast instead of silently letting attackers through.
/// </summary>
public sealed class RequestBlockingOptionsValidatorTests
{
    private readonly RequestBlockingOptionsValidator _validator = new();

    [Fact]
    public void DefaultOptionsAreValid()
        => Assert.True(_validator.Validate(null, new RequestBlockingOptions()).Succeeded);

    [Fact]
    public void ACompleteRealisticConfigurationIsValid()
    {
        var options = new RequestBlockingOptions
        {
            CountryHeaderName = "CF-IPCountry",
            ClientIpHeaderName = "CF-Connecting-IP",
            TrustedProxyIpRanges = ["173.245.48.0/20"],
            StatusCode = 403,
            EmitBlockReasonHeader = true
        };
        options.AllowOnlyNetherlands();
        options.BlockIpRanges("203.0.113.0/24");
        options.BlockIpAddresses("198.51.100.7");
        options.BlockUserAgentTokens("sqlmap");
        options.BlockPaths("/wp-admin*");
        options.ExcludePaths("/health");
        options.AutoBan.Enabled = true;

        Assert.True(_validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData("AllowedIpRanges", "203.0.113.0")]
    [InlineData("BlockedIpRanges", "not-a-range")]
    [InlineData("AllowedIpRanges", "203.0.113.0/33")]
    [InlineData("BlockedIpRanges", "2001:db8::/129")]
    public void InvalidCidrRangeFails(string list, string value)
    {
        var options = new RequestBlockingOptions();
        ListOf(options, list).Add(value);

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains(list) && failure.Contains(value));
    }

    [Theory]
    [InlineData("AllowedIpAddresses", "203.0.113.0/24")]
    [InlineData("BlockedIpAddresses", "not-an-address")]
    public void InvalidExactIpAddressFails(string list, string value)
    {
        var options = new RequestBlockingOptions();
        ListOf(options, list).Add(value);

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains(list));
    }

    [Theory]
    [InlineData("AllowedCountries", "Netherlands")]
    [InlineData("BlockedCountries", "U")]
    public void InvalidCountryCodeFails(string list, string value)
    {
        var options = new RequestBlockingOptions();
        ListOf(options, list).Add(value);

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("ISO 3166-1 alpha-2"));
    }

    [Fact]
    public void CountryInBothListsFails()
    {
        var options = new RequestBlockingOptions();
        options.AllowOnlyCountries("NL", "BE");
        options.BlockCountries("be");

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("'BE'"));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(399)]
    [InlineData(600)]
    public void NonBlockingStatusCodeFails(int statusCode)
    {
        var options = new RequestBlockingOptions { StatusCode = statusCode };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("StatusCode"));
    }

    [Fact]
    public void ClientIpHeaderWithoutTrustedProxiesFails()
    {
        var options = new RequestBlockingOptions { ClientIpHeaderName = "X-Forwarded-For" };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("ClientIpHeaderName"));
    }

    [Fact]
    public void CountryHeaderWithoutTrustedProxiesFails()
    {
        var options = new RequestBlockingOptions { CountryHeaderName = "CF-IPCountry" };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("CountryHeaderName"));
    }

    [Fact]
    public void EmptyUserAgentTokenOrPathPatternFails()
    {
        var options = new RequestBlockingOptions();
        options.BlockUserAgentTokens(" ");
        options.BlockPaths("");

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Equal(2, result.Failures.Count());
    }

    [Fact]
    public void ExcludedPathWithoutRootSlashFails()
    {
        var options = new RequestBlockingOptions();
        options.ExcludePaths("health");

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("ExcludedPaths"));
    }

    [Theory]
    [InlineData(0, 300, 1800)]
    [InlineData(10, 0, 1800)]
    [InlineData(10, 300, 0)]
    public void InvalidAutoBanSettingsFail(int threshold, int windowSeconds, int banSeconds)
    {
        var options = new RequestBlockingOptions
        {
            AutoBan = new AutoBanOptions
            {
                Enabled = true,
                Threshold = threshold,
                Window = TimeSpan.FromSeconds(windowSeconds),
                BanDuration = TimeSpan.FromSeconds(banSeconds)
            }
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("AutoBan"));
    }

    [Fact]
    public void SuspiciousStatusCodesMustBeValidWhenCountingIsEnabled()
    {
        var options = new RequestBlockingOptions
        {
            AutoBan = new AutoBanOptions
            {
                Enabled = true,
                CountSuspiciousStatusCodes = true,
                SuspiciousStatusCodes = [999]
            }
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("999"));
    }

    [Fact]
    public void NullOptionsAreRejected()
        => Assert.Throws<ArgumentNullException>(() => _validator.Validate(null, null!));

    private static List<string> ListOf(RequestBlockingOptions options, string name) => name switch
    {
        "AllowedIpRanges" => options.AllowedIpRanges,
        "BlockedIpRanges" => options.BlockedIpRanges,
        "AllowedIpAddresses" => options.AllowedIpAddresses,
        "BlockedIpAddresses" => options.BlockedIpAddresses,
        "AllowedCountries" => options.AllowedCountries,
        _ => options.BlockedCountries
    };
}
