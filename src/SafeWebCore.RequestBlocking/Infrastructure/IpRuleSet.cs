using System.Net;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// An immutable set of exact IP addresses and CIDR ranges, built once from the configured strings.
/// </summary>
internal sealed class IpRuleSet
{
    private readonly HashSet<IPAddress> _addresses;
    private readonly CidrRange[] _ranges;

    /// <summary>Creates an empty rule set.</summary>
    private IpRuleSet()
    {
        _addresses = [];
        _ranges = [];
    }

    /// <summary>
    /// Creates a rule set from address and CIDR strings. Values that cannot be parsed are ignored here;
    /// <see cref="RequestBlockingOptionsValidator"/> rejects them at startup so this never hides a typo.
    /// </summary>
    /// <param name="addresses">Exact IP addresses.</param>
    /// <param name="cidrRanges">CIDR ranges.</param>
    public IpRuleSet(IEnumerable<string>? addresses, IEnumerable<string>? cidrRanges)
    {
        _addresses = addresses is null ? [] : ParseAddresses(addresses);
        _ranges = cidrRanges is null ? [] : ParseRanges(cidrRanges);
    }

    /// <summary>An empty rule set.</summary>
    public static IpRuleSet Empty { get; } = new();

    /// <summary>Number of configured entries.</summary>
    public int Count => _addresses.Count + _ranges.Length;

    /// <summary>
    /// Matches an exact address entry only.
    /// </summary>
    /// <param name="address">The address to test.</param>
    /// <returns><see langword="true"/> when the address is listed explicitly.</returns>
    public bool ContainsAddress(IPAddress? address)
        => address is not null && _addresses.Count > 0 && _addresses.Contains(Normalize(address));

    /// <summary>
    /// Matches a CIDR range entry only.
    /// </summary>
    /// <param name="address">The address to test.</param>
    /// <returns><see langword="true"/> when the address falls inside a configured range.</returns>
    public bool ContainsRange(IPAddress? address)
        => address is not null && Array.Exists(_ranges, range => range.Contains(address));

    /// <summary>
    /// Matches an exact address or a range.
    /// </summary>
    /// <param name="address">The address to test.</param>
    /// <returns><see langword="true"/> when the address matches any entry.</returns>
    public bool Contains(IPAddress? address)
        => ContainsAddress(address) || ContainsRange(address);

    /// <summary>
    /// Maps an IPv4-mapped IPv6 address back to IPv4 so <c>::ffff:203.0.113.7</c> matches <c>203.0.113.7</c>.
    /// </summary>
    /// <param name="address">The address to normalize.</param>
    /// <returns>The normalized address.</returns>
    public static IPAddress Normalize(IPAddress address)
        => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    private static HashSet<IPAddress> ParseAddresses(IEnumerable<string> addresses)
    {
        var set = new HashSet<IPAddress>();
        foreach (var value in addresses)
        {
            if (IPAddress.TryParse(value?.Trim(), out var parsed))
            {
                set.Add(Normalize(parsed));
            }
        }

        return set;
    }

    private static CidrRange[] ParseRanges(IEnumerable<string> cidrRanges)
    {
        var ranges = new List<CidrRange>();
        foreach (var value in cidrRanges)
        {
            if (CidrRange.TryParse(value, out var range))
            {
                ranges.Add(range);
            }
        }

        return [.. ranges];
    }
}
