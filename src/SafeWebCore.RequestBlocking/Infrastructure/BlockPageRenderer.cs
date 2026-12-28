using System.Net;
using System.Text;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Renders the optional page (or plain-text body) a blocked client receives, with the placeholders
/// <c>{reason}</c>, <c>{statusCode}</c>, <c>{requestId}</c>, <c>{ipAddress}</c>, <c>{country}</c> and
/// <c>{path}</c> filled in.
/// </summary>
/// <remarks>
/// Every substituted value is HTML-encoded for the page variant, so a hostile request path cannot inject
/// markup into the page you serve to a real visitor.
/// </remarks>
internal static class BlockPageRenderer
{
    /// <summary>
    /// The built-in page served to a browser when <c>UseHtmlPageForBrowsers</c> is enabled and no custom page
    /// is configured: self-contained, no external assets and no JavaScript.
    /// </summary>
    public const string DefaultHtmlPage =
        """
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="robots" content="noindex">
        <title>Access denied</title>
        <style>
        :root { color-scheme: light dark; }
        body { margin: 0; min-height: 100vh; display: grid; place-items: center;
               font-family: system-ui, -apple-system, "Segoe UI", sans-serif; background: #f6f7f9; color: #1b1f24; }
        main { max-width: 34rem; padding: 2.5rem 2rem; background: #fff; border-radius: .75rem;
               box-shadow: 0 1px 3px rgba(0,0,0,.12); }
        h1 { margin: 0 0 .75rem; font-size: 1.5rem; }
        p { margin: 0 0 1rem; line-height: 1.55; }
        code { font-size: .8125rem; color: #5b6470; }
        @media (prefers-color-scheme: dark) {
          body { background: #16181c; color: #e8eaed; }
          main { background: #1f2227; box-shadow: none; }
          code { color: #9aa4b2; }
        }
        </style>
        </head>
        <body>
        <main>
        <h1>Access denied</h1>
        <p>This site is not available from your network.</p>
        <p><code>Status {statusCode} &middot; Reason {reason} &middot; Reference {requestId}</code></p>
        </main>
        </body>
        </html>
        """;

    /// <summary>
    /// Replaces the placeholders in <paramref name="template"/>, HTML-encoding the values.
    /// </summary>
    /// <param name="template">The page template.</param>
    /// <param name="reason">The block reason.</param>
    /// <param name="statusCode">The response status code.</param>
    /// <param name="requestId">The request identifier (<c>HttpContext.TraceIdentifier</c>).</param>
    /// <param name="ipAddress">The client address, when known.</param>
    /// <param name="country">The resolved country code, when known.</param>
    /// <param name="path">The request path.</param>
    /// <returns>The rendered HTML.</returns>
    public static string RenderHtml(
        string template,
        string reason,
        int statusCode,
        string requestId,
        string? ipAddress,
        string? country,
        string path)
        => Render(
            template,
            new RenderValues(reason, statusCode, requestId, ipAddress, country, path),
            encode: true);

    /// <summary>
    /// Replaces the placeholders in <paramref name="template"/> for a plain-text body.
    /// </summary>
    /// <param name="template">The body template.</param>
    /// <param name="reason">The block reason.</param>
    /// <param name="statusCode">The response status code.</param>
    /// <param name="requestId">The request identifier.</param>
    /// <param name="ipAddress">The client address, when known.</param>
    /// <param name="country">The resolved country code, when known.</param>
    /// <param name="path">The request path.</param>
    /// <returns>The rendered body.</returns>
    public static string RenderPlainText(
        string template,
        string reason,
        int statusCode,
        string requestId,
        string? ipAddress,
        string? country,
        string path)
        => Render(
            template,
            new RenderValues(reason, statusCode, requestId, ipAddress, country, path),
            encode: false);

    /// <summary>
    /// Builds a minimal, self-contained page (inline CSS, no external assets, no JavaScript) for the given
    /// title and message, for use by <c>UseBlockedHtmlPage</c>.
    /// </summary>
    /// <param name="title">The page heading.</param>
    /// <param name="message">The explanation shown to the visitor.</param>
    /// <param name="contactUrl">An optional contact link.</param>
    /// <returns>An HTML document with the runtime placeholders still in place.</returns>
    public static string BuildPage(string title, string message, string? contactUrl)
    {
        var builder = new StringBuilder(DefaultHtmlPage.Length + title.Length + message.Length + 256);

        builder.AppendLine("<!DOCTYPE html>");
        builder.AppendLine("<html lang=\"en\">");
        builder.AppendLine("<head>");
        builder.AppendLine("<meta charset=\"utf-8\">");
        builder.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        builder.AppendLine("<meta name=\"robots\" content=\"noindex\">");
        builder.Append("<title>").Append(WebUtility.HtmlEncode(title)).AppendLine("</title>");
        builder.AppendLine("<style>");
        builder.AppendLine(":root { color-scheme: light dark; }");
        builder.AppendLine("body { margin: 0; min-height: 100vh; display: grid; place-items: center; font-family: system-ui, -apple-system, \"Segoe UI\", sans-serif; background: #f6f7f9; color: #1b1f24; }");
        builder.AppendLine("main { max-width: 34rem; padding: 2.5rem 2rem; background: #fff; border-radius: .75rem; box-shadow: 0 1px 3px rgba(0,0,0,.12); }");
        builder.AppendLine("h1 { margin: 0 0 .75rem; font-size: 1.5rem; }");
        builder.AppendLine("p { margin: 0 0 1rem; line-height: 1.55; }");
        builder.AppendLine("code { font-size: .8125rem; color: #5b6470; }");
        builder.AppendLine("@media (prefers-color-scheme: dark) { body { background: #16181c; color: #e8eaed; } main { background: #1f2227; box-shadow: none; } code { color: #9aa4b2; } }");
        builder.AppendLine("</style>");
        builder.AppendLine("</head>");
        builder.AppendLine("<body>");
        builder.AppendLine("<main>");
        builder.Append("<h1>").Append(WebUtility.HtmlEncode(title)).AppendLine("</h1>");
        builder.Append("<p>").Append(WebUtility.HtmlEncode(message)).AppendLine("</p>");

        if (!string.IsNullOrWhiteSpace(contactUrl))
        {
            builder.Append("<p><a href=\"").Append(WebUtility.HtmlEncode(contactUrl)).AppendLine("\">Contact</a></p>");
        }

        builder.AppendLine("<p><code>Status {statusCode} &middot; Reference {requestId}</code></p>");
        builder.AppendLine("</main>");
        builder.AppendLine("</body>");
        builder.AppendLine("</html>");

        return builder.ToString();
    }

    private static string Render(string template, RenderValues values, bool encode)
    {
        var builder = new StringBuilder(template.Length + 64);
        builder.Append(template);

        Replace(builder, "{reason}", values.Reason, encode);
        Replace(builder, "{statusCode}", values.StatusCode.ToString(System.Globalization.CultureInfo.InvariantCulture), encode);
        Replace(builder, "{requestId}", values.RequestId, encode);
        Replace(builder, "{ipAddress}", values.IpAddress ?? "unknown", encode);
        Replace(builder, "{country}", values.Country ?? "unknown", encode);
        Replace(builder, "{path}", values.Path, encode);

        return builder.ToString();
    }

    /// <summary>The per-request values that replace the placeholders.</summary>
    private readonly record struct RenderValues(
        string Reason,
        int StatusCode,
        string RequestId,
        string? IpAddress,
        string? Country,
        string Path);

    private static void Replace(StringBuilder builder, string placeholder, string value, bool encode)
        => builder.Replace(placeholder, encode ? WebUtility.HtmlEncode(value) : value);
}
