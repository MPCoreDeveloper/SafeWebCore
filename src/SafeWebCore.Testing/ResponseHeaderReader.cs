using System.Net.Http;

namespace SafeWebCore.Testing;

/// <summary>
/// Reads a header value from either the response headers or the content headers, reporting absence
/// instead of throwing for a content-only header name such as <c>Content-Type</c>.
/// </summary>
internal static class ResponseHeaderReader
{
    internal static string[]? TryGetValues(HttpResponseMessage response, string headerName)
    {
        if (response.Headers.TryGetValues(headerName, out var values))
        {
            return [.. values];
        }

        if (response.Content is not null && response.Content.Headers.TryGetValues(headerName, out values))
        {
            return [.. values];
        }

        return null;
    }
}
