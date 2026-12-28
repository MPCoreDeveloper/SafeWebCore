using Microsoft.AspNetCore.Http;
using SafeWebCore.RequestBlocking.Options;
using SafeWebCore.RequestBlocking.Presets;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// Pins the documented defaults and the one-liner helpers, because these are the values every
/// consumer silently relies on.
/// </summary>
public sealed class RequestBlockingOptionsDefaultsTests
{
    [Fact]
    public void DefaultsAreConservativeAndDoNotBlockAnything()
    {
        var options = new RequestBlockingOptions();

        Assert.True(options.Enabled);
        Assert.Equal(StatusCodes.Status403Forbidden, options.StatusCode);
        Assert.Null(options.ResponseBody);
        Assert.False(options.EmitBlockReasonHeader);
        Assert.True(options.LogBlockedRequests);
        Assert.False(options.BlockUnknownCountry);

        Assert.Empty(options.AllowedIpAddresses);
        Assert.Empty(options.AllowedIpRanges);
        Assert.Empty(options.BlockedIpAddresses);
        Assert.Empty(options.BlockedIpRanges);
        Assert.Empty(options.AllowedCountries);
        Assert.Empty(options.BlockedCountries);
        Assert.Empty(options.BlockedUserAgentTokens);
        Assert.Empty(options.BlockedPathPatterns);
        Assert.Empty(options.ExcludedPaths);
        Assert.Empty(options.TrustedProxyIpRanges);
        Assert.Equal(string.Empty, options.ClientIpHeaderName);
        Assert.Equal(string.Empty, options.CountryHeaderName);
    }

    [Fact]
    public void AutoBanIsOptInWithDocumentedDefaults()
    {
        var autoBan = new RequestBlockingOptions().AutoBan;

        Assert.False(autoBan.Enabled);
        Assert.Equal(10, autoBan.Threshold);
        Assert.Equal(TimeSpan.FromMinutes(5), autoBan.Window);
        Assert.Equal(TimeSpan.FromMinutes(30), autoBan.BanDuration);
        Assert.True(autoBan.CountBlockedRequests);
        Assert.False(autoBan.CountSuspiciousStatusCodes);
        Assert.Equal(
            [StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound],
            autoBan.SuspiciousStatusCodes);
    }

    [Fact]
    public void DefaultSectionNameIsDocumented()
    {
        Assert.Equal("SafeWebCore:RequestBlocking", RequestBlockingOptions.DefaultSectionName);
    }

    [Fact]
    public void PresetsContainTheExpectedCountryCodes()
    {
        Assert.Equal(["NL"], CountryPresets.Netherlands);
        Assert.Equal(["NL", "BE", "LU"], CountryPresets.Benelux);
        Assert.Equal(27, CountryPresets.EuropeanUnion.Length);
        Assert.Contains("NL", CountryPresets.EuropeanUnion);
        Assert.Equal(30, CountryPresets.EuropeanEconomicArea.Length);
        Assert.Contains("NO", CountryPresets.EuropeanEconomicArea);
    }

    [Fact]
    public void AllowOnlyPresetsReplaceTheAllowList()
    {
        var options = new RequestBlockingOptions();
        options.AllowOnlyCountries("US");

        options.AllowOnlyNetherlands();
        Assert.Equal(["NL"], options.AllowedCountries);

        options.AllowOnlyBenelux();
        Assert.Equal(["NL", "BE", "LU"], options.AllowedCountries);

        options.AllowOnlyEuropeanUnion();
        Assert.DoesNotContain("US", options.AllowedCountries);
        Assert.Contains("NL", options.AllowedCountries);
    }

    [Fact]
    public void HelpersAppendAndReturnTheSameInstance()
    {
        var options = new RequestBlockingOptions();

        var returned = options
            .BlockCountries("US", "CN")
            .BlockIpRanges("203.0.113.0/24")
            .BlockIpAddresses("198.51.100.7")
            .BlockUserAgentTokens("sqlmap")
            .BlockPaths("/wp-login.php")
            .ExcludePaths("/health")
            .AllowIpAddresses("192.0.2.10")
            .AllowIpRanges("192.0.2.0/28");

        Assert.Same(options, returned);
        Assert.Equal(["US", "CN"], options.BlockedCountries);
        Assert.Equal(["203.0.113.0/24"], options.BlockedIpRanges);
        Assert.Equal(["198.51.100.7"], options.BlockedIpAddresses);
        Assert.Equal(["sqlmap"], options.BlockedUserAgentTokens);
        Assert.Equal(["/wp-login.php"], options.BlockedPathPatterns);
        Assert.Equal(["/health"], options.ExcludedPaths);
        Assert.Equal(["192.0.2.10"], options.AllowedIpAddresses);
        Assert.Equal(["192.0.2.0/28"], options.AllowedIpRanges);
    }

    [Fact]
    public void HeaderHelpersConfigureHeaderAndTrustedProxiesTogether()
    {
        var options = new RequestBlockingOptions();

        options
            .UseCountryHeader("CF-IPCountry", "173.245.48.0/20")
            .UseClientIpHeader("CF-Connecting-IP", "173.245.48.0/20");

        Assert.Equal("CF-IPCountry", options.CountryHeaderName);
        Assert.Equal("CF-Connecting-IP", options.ClientIpHeaderName);
        Assert.Equal(["173.245.48.0/20", "173.245.48.0/20"], options.TrustedProxyIpRanges);
    }

    [Fact]
    public void HelpersRejectNullArguments()
    {
        RequestBlockingOptions options = null!;

        Assert.Throws<ArgumentNullException>(() => options.AllowOnlyCountries("NL"));
        Assert.Throws<ArgumentNullException>(() => options.AllowOnlyNetherlands());
        Assert.Throws<ArgumentNullException>(() => options.AllowOnlyBenelux());
        Assert.Throws<ArgumentNullException>(() => options.AllowOnlyEuropeanUnion());
        Assert.Throws<ArgumentNullException>(() => options.BlockCountries("US"));
        Assert.Throws<ArgumentNullException>(() => options.BlockIpRanges("203.0.113.0/24"));
        Assert.Throws<ArgumentNullException>(() => options.BlockIpAddresses("203.0.113.7"));
        Assert.Throws<ArgumentNullException>(() => options.BlockUserAgentTokens("sqlmap"));
        Assert.Throws<ArgumentNullException>(() => options.BlockPaths("/wp-admin*"));
        Assert.Throws<ArgumentNullException>(() => options.ExcludePaths("/health"));
        Assert.Throws<ArgumentNullException>(() => options.AllowIpAddresses("192.0.2.1"));
        Assert.Throws<ArgumentNullException>(() => options.AllowIpRanges("192.0.2.0/24"));
        Assert.Throws<ArgumentNullException>(() => options.UseCountryHeader("CF-IPCountry"));
        Assert.Throws<ArgumentNullException>(() => options.UseClientIpHeader("CF-Connecting-IP"));
    }

    [Fact]
    public void HeaderHelpersRejectAnEmptyHeaderName()
    {
        var options = new RequestBlockingOptions();

        Assert.Throws<ArgumentException>(() => options.UseCountryHeader(" "));
        Assert.Throws<ArgumentException>(() => options.UseClientIpHeader(string.Empty));
    }
}
