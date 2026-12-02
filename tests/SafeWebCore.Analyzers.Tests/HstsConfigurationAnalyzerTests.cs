using System.Globalization;
using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC005: HSTS max-age below one year.
/// </summary>
public sealed class HstsConfigurationAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc005ForShortMaxAgeMemberAccess()
    {
        const string source = """
            public sealed class Options
            {
                public string HstsValue { get; set; } = "";
            }

            public static class Program
            {
                public static void Configure(Options options)
                {
                    options.HstsValue = "max-age=3600";
                }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new HstsConfigurationAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC005"));
        Assert.Contains("3600", diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task ReportsSwc005ForShortMaxAgeObjectInitializer()
    {
        const string source = """
            public sealed class Options
            {
                public string HstsValue { get; set; } = "";
            }

            public static class Program
            {
                public static Options Create() => new Options { HstsValue = "max-age=600; includeSubDomains" };
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new HstsConfigurationAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Single(diagnostics.Where(d => d.Id == "SWC005"));
    }

    [Fact]
    public async Task DoesNotReportSwc005ForOneYearMaxAge()
    {
        const string source = """
            public sealed class Options
            {
                public string HstsValue { get; set; } = "";
            }

            public static class Program
            {
                public static void Configure(Options options)
                {
                    options.HstsValue = "max-age=31536000; includeSubDomains";
                }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new HstsConfigurationAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC005");
    }

    [Fact]
    public async Task DoesNotReportSwc005ForUnrelatedCacheControlStyleString()
    {
        // A max-age on a non-HSTS property (for example Cache-Control) must not be flagged.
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

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new HstsConfigurationAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Empty(diagnostics);
    }
}
