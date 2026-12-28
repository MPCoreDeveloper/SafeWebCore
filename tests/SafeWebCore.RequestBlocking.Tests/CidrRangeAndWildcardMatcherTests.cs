using System.Net;
using SafeWebCore.RequestBlocking.Infrastructure;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// The two matching primitives behind every rule: CIDR ranges and wildcard paths.
/// </summary>
public sealed class CidrRangeAndWildcardMatcherTests
{
    [Theory]
    [InlineData("203.0.113.0/24", "203.0.113.0", true)]
    [InlineData("203.0.113.0/24", "203.0.113.255", true)]
    [InlineData("203.0.113.0/24", "203.0.114.0", false)]
    [InlineData("203.0.113.7/32", "203.0.113.7", true)]
    [InlineData("203.0.113.7/32", "203.0.113.8", false)]
    [InlineData("0.0.0.0/0", "8.8.8.8", true)]
    [InlineData("2001:db8::/32", "2001:db8:ffff::1", true)]
    [InlineData("2001:db8::/32", "2001:db9::1", false)]
    [InlineData("2001:db8::/128", "2001:db8::", true)]
    [InlineData("2001:db8::/128", "2001:db8::1", false)]
    public void ContainsMatchesTheExpectedAddresses(string range, string address, bool expected)
    {
        Assert.True(CidrRange.TryParse(range, out var parsed));
        Assert.Equal(expected, parsed.Contains(IPAddress.Parse(address)));
    }

    [Fact]
    public void HostBitsAreMaskedSoASloppyRangeStillWorks()
    {
        Assert.True(CidrRange.TryParse("203.0.113.200/24", out var parsed));

        Assert.True(parsed.Contains(IPAddress.Parse("203.0.113.1")));
        Assert.False(parsed.Contains(IPAddress.Parse("203.0.114.1")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("203.0.113.7")]
    [InlineData("/24")]
    [InlineData("203.0.113.0/")]
    [InlineData("203.0.113.0/abc")]
    [InlineData("203.0.113.0/33")]
    [InlineData("2001:db8::/129")]
    [InlineData("garbage/24")]
    public void TryParseRejectsInvalidInput(string? value)
        => Assert.False(CidrRange.TryParse(value, out _));

    [Fact]
    public void DefaultRangeMatchesNothing()
    {
        var range = default(CidrRange);

        Assert.False(range.Contains(IPAddress.Parse("203.0.113.7")));
        Assert.False(range.Contains(null));
    }

    [Theory]
    [InlineData("/wp-admin", "/wp-admin", true)]
    [InlineData("/WP-ADMIN", "/wp-admin", true)]
    [InlineData("/wp-admin/setup.php", "/wp-admin*", true)]
    [InlineData("/blog/wp-admin", "*wp-admin*", true)]
    [InlineData("/wp-admin", "/wp-admin*", true)]
    [InlineData("/shop", "/wp-admin*", false)]
    [InlineData("/shell.php", "*.php", true)]
    [InlineData("/shell.php/", "*.php", false)]
    [InlineData("/admin/1.php", "/admin/?.php", true)]
    [InlineData("/admin/12.php", "/admin/?.php", false)]
    [InlineData("/", "*", true)]
    [InlineData("/", "", false)]
    public void WildcardMatcherMatchesAsDocumented(string path, string pattern, bool expected)
        => Assert.Equal(expected, WildcardMatcher.IsMatch(path, pattern));

    [Fact]
    public void WildcardMatcherRejectsANullPath()
        => Assert.False(WildcardMatcher.IsMatch(null, "*"));
}
