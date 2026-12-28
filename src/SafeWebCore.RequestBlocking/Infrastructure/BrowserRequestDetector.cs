using Microsoft.AspNetCore.Http;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Decides whether a blocked request comes from a web client (a browser navigation) or from a machine
/// (an API call, a script, a health probe).
/// </summary>
/// <remarks>
/// <para>
/// A browser is recognised by <c>Accept: text/html</c>. When the client sends Fetch Metadata
/// (<c>Sec-Fetch-Mode</c>), only <c>navigate</c> counts as a page load: a <c>fetch()</c>/XHR from a browser is
/// an API call and gets the status code, not the HTML page.
/// </para>
/// <para>
/// A request without an <c>Accept</c> header (curl, most SDKs, many health probes) is treated as a machine,
/// so it receives the configured status code only.
/// </para>
/// </remarks>
internal static class BrowserRequestDetector
{
    /// <summary>
    /// Returns <see langword="true"/> when the request looks like a browser page navigation.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <returns><see langword="true"/> for a browser navigation.</returns>
    public static bool IsBrowserRequest(HttpContext context)
    {
        var accept = context.Request.Headers.Accept.ToString();
        if (accept.Length == 0 || !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var fetchMode = context.Request.Headers["Sec-Fetch-Mode"].ToString();
        if (fetchMode.Length > 0)
        {
            return fetchMode.Equals("navigate", StringComparison.OrdinalIgnoreCase);
        }

        var requestedWith = context.Request.Headers.XRequestedWith.ToString();
        return !requestedWith.Equals("XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
    }
}
