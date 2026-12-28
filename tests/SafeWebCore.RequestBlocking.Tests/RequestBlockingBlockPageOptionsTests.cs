using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Tests;

/// <summary>
/// The block-page helpers, their guards, the placeholder renderer and the validation of the page settings.
/// </summary>
public sealed class RequestBlockingBlockPageOptionsTests
{
    [Fact]
    public void PageSettingsAreOffByDefault()
    {
        var options = new RequestBlockingOptions();

        Assert.False(options.UseHtmlPageForBrowsers);
        Assert.Null(options.HtmlPageBody);
        Assert.Equal("text/html; charset=utf-8", options.HtmlContentType);
    }

    [Fact]
    public void UseBlockedHtmlPageBuildsASelfContainedPage()
    {
        var options = new RequestBlockingOptions();

        var returned = options.UseBlockedHtmlPage(
            "Geen toegang",
            "Deze site is alleen vanuit Nederland bereikbaar.",
            "mailto:info@example.nl");

        Assert.Same(options, returned);
        Assert.True(options.UseHtmlPageForBrowsers);

        var page = options.HtmlPageBody!;
        Assert.Contains("<!DOCTYPE html>", page, StringComparison.Ordinal);
        Assert.Contains("Geen toegang", page, StringComparison.Ordinal);
        Assert.Contains("alleen vanuit Nederland", page, StringComparison.Ordinal);
        Assert.Contains("mailto:info@example.nl", page, StringComparison.Ordinal);
        Assert.Contains("{statusCode}", page, StringComparison.Ordinal);
        Assert.Contains("{requestId}", page, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", page, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("src=\"http", page, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UseBlockedHtmlPageEncodesTheTitleAndMessage()
    {
        var options = new RequestBlockingOptions();

        options.UseBlockedHtmlPage("<script>x</script>", "<b>no</b>");

        Assert.Contains("&lt;script&gt;", options.HtmlPageBody!, StringComparison.Ordinal);
        Assert.DoesNotContain("<script>x", options.HtmlPageBody!, StringComparison.Ordinal);
    }

    [Fact]
    public void UseBlockedHtmlPageGuardsItsArguments()
    {
        RequestBlockingOptions options = null!;

        Assert.Throws<ArgumentNullException>(() => options.UseBlockedHtmlPage("t", "m"));
        Assert.Throws<ArgumentException>(() => new RequestBlockingOptions().UseBlockedHtmlPage(" ", "m"));
        Assert.Throws<ArgumentException>(() => new RequestBlockingOptions().UseBlockedHtmlPage("t", " "));
    }

    [Fact]
    public void UseBlockedHtmlPageFromFileReadsTheFileOnce()
    {
        var path = Path.Combine(Path.GetTempPath(), "swc-blocked-" + Guid.NewGuid().ToString("N") + ".html");
        File.WriteAllText(path, "<h1>Blocked</h1>");

        try
        {
            var options = new RequestBlockingOptions();

            options.UseBlockedHtmlPageFromFile(path);

            Assert.True(options.UseHtmlPageForBrowsers);
            Assert.Equal("<h1>Blocked</h1>", options.HtmlPageBody);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void UseBlockedHtmlPageFromFileFailsFastForAMissingFile()
    {
        var missing = Path.Combine(Path.GetTempPath(), "swc-missing-" + Guid.NewGuid().ToString("N") + ".html");

        Assert.Throws<FileNotFoundException>(
            () => new RequestBlockingOptions().UseBlockedHtmlPageFromFile(missing));
    }

    [Fact]
    public void UseBlockedHtmlPageFromFileGuardsItsArguments()
    {
        RequestBlockingOptions options = null!;

        Assert.Throws<ArgumentNullException>(() => options.UseBlockedHtmlPageFromFile("x.html"));
        Assert.Throws<ArgumentException>(() => new RequestBlockingOptions().UseBlockedHtmlPageFromFile(" "));
    }

    [Fact]
    public void RendererReplacesEveryPlaceholderAndEncodesTheHtmlVariant()
    {
        var template = "{reason}|{statusCode}|{requestId}|{ipAddress}|{country}|{path}";

        var html = BlockPageRenderer.RenderHtml(template, "Country", 403, "id-1", "203.0.113.7", "US", "/a<b>");
        var text = BlockPageRenderer.RenderPlainText(template, "Country", 403, "id-1", null, null, "/a<b>");

        Assert.Equal("Country|403|id-1|203.0.113.7|US|/a&lt;b&gt;", html);
        Assert.Equal("Country|403|id-1|unknown|unknown|/a<b>", text);
    }

    [Fact]
    public void BuiltInPageIsSelfContainedAndKeepsThePlaceholders()
    {
        Assert.Contains("{statusCode}", BlockPageRenderer.DefaultHtmlPage, StringComparison.Ordinal);
        Assert.Contains("{requestId}", BlockPageRenderer.DefaultHtmlPage, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", BlockPageRenderer.DefaultHtmlPage, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("src=\"http", BlockPageRenderer.DefaultHtmlPage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidatorRejectsAWhitespacePage()
    {
        var options = new RequestBlockingOptions { HtmlPageBody = "   " };

        var result = new RequestBlockingOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("HtmlPageBody"));
    }

    [Theory]
    [InlineData("blocked")]
    [InlineData("text/html\r\nX-Injected: 1")]
    public void ValidatorRejectsAnInvalidContentType(string contentType)
    {
        var options = new RequestBlockingOptions { HtmlContentType = contentType };

        var result = new RequestBlockingOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, failure => failure.Contains("HtmlContentType"));
    }

    [Fact]
    public void ValidatorAcceptsACustomContentTypeAndABuiltInPage()
    {
        var options = new RequestBlockingOptions
        {
            UseHtmlPageForBrowsers = true,
            HtmlContentType = "application/xhtml+xml"
        };

        Assert.True(new RequestBlockingOptionsValidator().Validate(null, options).Succeeded);
    }
}
