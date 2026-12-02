using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Edge cases for the pattern analyzers: interpolated strings, the bare <c>https:</c> scheme, HSTS
/// <c>max-age</c> parsing variants and whitespace-only <c>object-src</c> values.
/// </summary>
public sealed class AnalyzerEdgeCaseTests
{
    [Fact]
    public async Task ReportsSwc003ForUnsafeInlineWithoutNonce()
    {
        const string source = """
            public static class Program
            {
                public static void Configure() => Set("script-src 'unsafe-inline'");
                private static void Set(string value) { }
            }
            """;

        var diagnostics = await RunAsync(new RiskyCspPatternAnalyzer(), source);

        Assert.Single(diagnostics.Where(d => d.Id == "SWC003"));
    }

    [Fact]
    public async Task DoesNotReportSwc003WhenNonceIsPresent()
    {
        const string source = """
            public static class Program
            {
                public static void Configure() => Set("script-src 'unsafe-inline' 'nonce-abc'");
                private static void Set(string value) { }
            }
            """;

        var diagnostics = await RunAsync(new RiskyCspPatternAnalyzer(), source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC003");
    }

    [Fact]
    public async Task ReportsSwc003ForInterpolatedString()
    {
        const string source = """
            public static class Program
            {
                public static void Configure(string directive)
                    => Set($"script-src 'unsafe-inline' {directive}");

                private static void Set(string value) { }
            }
            """;

        var diagnostics = await RunAsync(new RiskyCspPatternAnalyzer(), source);

        Assert.Single(diagnostics.Where(d => d.Id == "SWC003"));
    }

    [Fact]
    public async Task ReportsSwc004ForBareHttpsScheme()
    {
        const string source = """
            public static class Program
            {
                public static void Configure() => Set("img-src https:");
                private static void Set(string value) { }
            }
            """;

        var diagnostics = await RunAsync(new RiskyCspPatternAnalyzer(), source);

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC004"));
        Assert.Contains("https:", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DoesNotReportSwc004ForFullHttpsOrigin()
    {
        const string source = """
            public static class Program
            {
                public static void Configure() => Set("img-src https://example.com");
                private static void Set(string value) { }
            }
            """;

        var diagnostics = await RunAsync(new RiskyCspPatternAnalyzer(), source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC004");
    }

    [Fact]
    public async Task ReportsSwc004ForWildcard()
    {
        const string source = """
            public static class Program
            {
                public static void Configure() => Set("default-src *");
                private static void Set(string value) { }
            }
            """;

        var diagnostics = await RunAsync(new RiskyCspPatternAnalyzer(), source);

        Assert.Single(diagnostics.Where(d => d.Id == "SWC004"));
    }

    [Fact]
    public async Task DoesNotReportSwc003ForHarmlessDirective()
    {
        const string source = """
            public static class Program
            {
                public static void Configure() => Set("img-src 'self'");
                private static void Set(string value) { }
            }
            """;

        var diagnostics = await RunAsync(new RiskyCspPatternAnalyzer(), source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC003");
    }

    [Fact]
    public async Task DoesNotReportSwc004ForSelfOnlyDirective()
    {
        const string source = """
            public static class Program
            {
                public static void Configure() => Set("img-src 'self' data:");
                private static void Set(string value) { }
            }
            """;

        var diagnostics = await RunAsync(new RiskyCspPatternAnalyzer(), source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC004");
    }

    [Fact]
    public async Task ReportsSwc005WhenMaxAgeIsNotTheFirstToken()
    {
        var diagnostics = await RunAsync(
            new HstsConfigurationAnalyzer(),
            HstsSource("includeSubDomains; max-age=3600"));

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC005"));
        Assert.Contains("3600", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DoesNotReportSwc005WhenMaxAgeIsMissing()
    {
        var diagnostics = await RunAsync(new HstsConfigurationAnalyzer(), HstsSource("includeSubDomains"));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC005");
    }

    [Fact]
    public async Task ReportsSwc005WhenWhitespaceFollowsTheEqualsSign()
    {
        var diagnostics = await RunAsync(new HstsConfigurationAnalyzer(), HstsSource("max-age= 3600"));

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC005"));
        Assert.Contains("3600", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DoesNotReportSwc005WhenMaxAgeHasNoDigits()
    {
        var diagnostics = await RunAsync(new HstsConfigurationAnalyzer(), HstsSource("max-age=; includeSubDomains"));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC005");
    }

    [Fact]
    public async Task DoesNotReportSwc005WhenMaxAgeIsOnlyWhitespace()
    {
        var diagnostics = await RunAsync(new HstsConfigurationAnalyzer(), HstsSource("max-age= "));

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task ReportsSwc005ForZeroMaxAge()
    {
        var diagnostics = await RunAsync(new HstsConfigurationAnalyzer(), HstsSource("max-age=0"));

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC005"));
        Assert.Contains("0", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private static string HstsSource(string value) => $$"""
        public sealed class Options
        {
            public string HstsValue { get; set; } = "";
        }

        public static class Program
        {
            public static void Configure(Options options)
            {
                options.HstsValue = "{{value}}";
            }
        }
        """;

    [Fact]
    public async Task DoesNotReportSwc006ForWhitespaceAssignment()
    {
        var diagnostics = await RunAsync(new CspObjectSrcAnalyzer(), ObjectSrcAssignmentSource("   "));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC006");
    }

    [Fact]
    public async Task DoesNotReportSwc006ForWhitespaceInvocationArgument()
    {
        var diagnostics = await RunAsync(new CspObjectSrcAnalyzer(), ObjectSrcInvocationSource("\"   \""));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC006");
    }

    [Fact]
    public async Task ReportsSwc006ForPermissiveInvocationArgument()
    {
        var diagnostics = await RunAsync(new CspObjectSrcAnalyzer(), ObjectSrcInvocationSource("\"'self'\""));

        Assert.Single(diagnostics.Where(d => d.Id == "SWC006"));
    }

    [Fact]
    public async Task DoesNotReportSwc006ForNoneInvocationArgument()
    {
        var diagnostics = await RunAsync(new CspObjectSrcAnalyzer(), ObjectSrcInvocationSource("\"'none'\""));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC006");
    }

    [Fact]
    public async Task DoesNotReportSwc006ForMultipleArguments()
    {
        var diagnostics = await RunAsync(new CspObjectSrcAnalyzer(), ObjectSrcInvocationSource("\"a\", \"b\""));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC006");
    }

    [Fact]
    public async Task DoesNotReportSwc006ForNonLiteralArgument()
    {
        var diagnostics = await RunAsync(new CspObjectSrcAnalyzer(), ObjectSrcInvocationSource("builder.ToString()"));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC006");
    }

    [Fact]
    public async Task DoesNotReportSwc006ForElementAccessAssignment()
    {
        const string source = """
            public static class Program
            {
                public static void Configure(string[] values)
                {
                    values[0] = "'self'";
                }
            }
            """;

        var diagnostics = await RunAsync(new CspObjectSrcAnalyzer(), source);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC006");
    }

    private static string ObjectSrcAssignmentSource(string literal) => $$"""
        public sealed class Options
        {
            public string ObjectSrc { get; set; } = "";
        }

        public static class Program
        {
            public static void Configure(Options options)
            {
                options.ObjectSrc = "{{literal}}";
            }
        }
        """;

    private static string ObjectSrcInvocationSource(string argument) => $$"""
        public sealed class Builder
        {
            public Builder ObjectSrc(string value) => this;
        }

        public static class Program
        {
            public static void Configure(Builder builder)
            {
                builder.ObjectSrc({{argument}});
            }
        }
        """;

    private static Task<ImmutableArray<Diagnostic>> RunAsync(DiagnosticAnalyzer analyzer, string source)
        => AnalyzerTestHost.GetDiagnosticsAsync(analyzer, source, TestContext.Current.CancellationToken);
}
