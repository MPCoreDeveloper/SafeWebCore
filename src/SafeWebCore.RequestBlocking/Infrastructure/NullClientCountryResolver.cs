using System.Net;
using SafeWebCore.RequestBlocking.Abstractions;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Default country resolver that never resolves anything.
/// </summary>
/// <remarks>
/// A country rule configured without a resolver and without a trusted country header blocks everything when
/// <c>AllowedCountries</c> is used, so <see cref="RequestBlockingOptionsValidator"/> points that out at startup.
/// </remarks>
internal sealed class NullClientCountryResolver : IClientCountryResolver
{
    /// <inheritdoc />
    public string? GetCountryCode(IPAddress ipAddress) => null;
}
