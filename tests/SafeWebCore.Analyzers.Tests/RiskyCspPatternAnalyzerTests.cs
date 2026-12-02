using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC003 (<c>'unsafe-inline'</c> without a nonce) and SWC004 (overly broad CSP sources).
/// </summary>
public sealed class RiskyCspPatternAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc003ForUnsafeInlineWithoutNonce()
    {
        const string source = """
            public static class Program
            {
                public static string Build() => "style-src 'unsafe-inline'";
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new RiskyCspPatternAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Contains(diagnostics, d => d.Id == "SWC003");
    }

    [Fact]
    public async Task DoesNotReportSwc003WhenNonceIsPresent()
    {
        const string source = """
            public static class Program
            {
                public static string Build() => "style-src 'unsafe-inline' 'nonce-abc123'";
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new RiskyCspPatternAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC003");
    }

    [Fact]
    public async Task ReportsSwc004ForWildcardSource()
    {
        const string source = """
            public static class Program
            {
                public static string Build() => "default-src *";
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new RiskyCspPatternAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Contains(diagnostics, d => d.Id == "SWC004");
    }

    [Fact]
    public async Task DoesNotReportSwc004ForSpecificOrigin()
    {
        const string source = """
            public static class Program
            {
                public static string Build() => "default-src 'self' https://cdn.example.com";
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new RiskyCspPatternAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC004");
    }
}
