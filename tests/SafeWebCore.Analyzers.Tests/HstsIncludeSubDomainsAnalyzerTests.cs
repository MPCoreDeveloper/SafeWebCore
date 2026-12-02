using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC007: an HSTS value with a max-age but without <c>includeSubDomains</c>.
/// </summary>
public sealed class HstsIncludeSubDomainsAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc007WhenMaxAgeLacksIncludeSubDomains()
    {
        var diagnostics = await RunAsync(HstsSource("max-age=31536000"));

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC007"));
        Assert.Contains("includeSubDomains", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DoesNotReportSwc007WhenIncludeSubDomainsIsPresent()
    {
        var diagnostics = await RunAsync(HstsSource("max-age=63072000; includeSubDomains; preload"));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC007");
    }

    [Fact]
    public async Task DoesNotReportSwc007ForCaseInsensitiveDirective()
    {
        var diagnostics = await RunAsync(HstsSource("max-age=31536000; INCLUDESUBDOMAINS"));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC007");
    }

    [Fact]
    public async Task DoesNotReportSwc007WhenNoMaxAgeIsSet()
    {
        var diagnostics = await RunAsync(HstsSource("preload"));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC007");
    }

    [Fact]
    public async Task DoesNotReportSwc007ForUnrelatedProperty()
    {
        const string source = """
            public sealed class Options
            {
                public string CacheControlValue { get; set; } = "";
            }

            public static class Program
            {
                public static void Configure(Options options)
                {
                    options.CacheControlValue = "max-age=60";
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc007ForNonLiteralAssignment()
    {
        const string source = """
            public sealed class Options
            {
                public string HstsValue { get; set; } = "";
            }

            public static class Program
            {
                public static void Configure(Options options, string value)
                {
                    options.HstsValue = value;
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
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

    private static Task<ImmutableArray<Diagnostic>> RunAsync(string source)
        => AnalyzerTestHost.GetDiagnosticsAsync(
            new HstsIncludeSubDomainsAnalyzer(),
            source,
            TestContext.Current.CancellationToken);
}
