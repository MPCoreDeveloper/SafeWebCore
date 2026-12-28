using System.Net;
using System.Net.Sockets;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// A CIDR range parsed once at startup that matches IPv4 and IPv6 addresses without further allocations.
/// </summary>
internal readonly struct CidrRange
{
    private readonly byte[]? _network;
    private readonly AddressFamily _addressFamily;

    private CidrRange(byte[] network, AddressFamily addressFamily, int prefixLength)
    {
        _network = network;
        _addressFamily = addressFamily;
        PrefixLength = prefixLength;
    }

    /// <summary>Number of network bits of this range.</summary>
    public int PrefixLength { get; }

    /// <summary>
    /// Parses <c>203.0.113.0/24</c> or <c>2001:db8::/32</c>. Returns <see langword="false"/> for anything else.
    /// </summary>
    /// <param name="value">The range text.</param>
    /// <param name="range">The parsed range.</param>
    /// <returns><see langword="true"/> when the value is a valid CIDR range.</returns>
    public static bool TryParse(string? value, out CidrRange range)
    {
        range = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.AsSpan().Trim();
        var slash = text.IndexOf('/');
        if (slash <= 0 || slash == text.Length - 1)
        {
            return false;
        }

        if (!IPAddress.TryParse(text[..slash], out var network))
        {
            return false;
        }

        if (!int.TryParse(text[(slash + 1)..], out var prefixLength))
        {
            return false;
        }

        network = IpRuleSet.Normalize(network);
        var bytes = network.GetAddressBytes();
        var maxPrefixLength = bytes.Length * 8;
        if (prefixLength < 0 || prefixLength > maxPrefixLength)
        {
            return false;
        }

        range = new CidrRange(Mask(bytes, prefixLength), network.AddressFamily, prefixLength);
        return true;
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="address"/> falls inside this range.
    /// </summary>
    /// <param name="address">The address to test.</param>
    /// <returns><see langword="true"/> when the address matches.</returns>
    public bool Contains(IPAddress? address)
    {
        if (address is null || _network is null)
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != _addressFamily)
        {
            return false;
        }

        var candidate = address.GetAddressBytes();
        var fullBytes = PrefixLength / 8;
        var remainingBits = PrefixLength % 8;

        if (fullBytes > 0 && !candidate.AsSpan(0, fullBytes).SequenceEqual(_network.AsSpan(0, fullBytes)))
        {
            return false;
        }

        if (remainingBits > 0)
        {
            var mask = (byte)(0xFF << (8 - remainingBits));
            if ((candidate[fullBytes] & mask) != _network[fullBytes])
            {
                return false;
            }
        }

        return true;
    }

    private static byte[] Mask(byte[] address, int prefixLength)
    {
        var result = new byte[address.Length];
        var fullBytes = prefixLength / 8;
        var remainingBits = prefixLength % 8;

        Array.Copy(address, result, fullBytes);

        if (remainingBits > 0)
        {
            result[fullBytes] = (byte)(address[fullBytes] & (byte)(0xFF << (8 - remainingBits)));
        }

        return result;
    }
}
