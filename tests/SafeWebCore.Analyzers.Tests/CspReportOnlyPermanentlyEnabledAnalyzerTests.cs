using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC002: <c>UseCspReportOnly = true</c> left enabled.
/// </summary>
public sealed class CspReportOnlyPermanentlyEnabledAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc002ForMemberAccessAssignment()
    {
        const string source = """
            public sealed class Options
            {
                public bool UseCspReportOnly { get; set; }
            }

            public static class Program
            {
                public static void Configure(Options options)
                {
                    options.UseCspReportOnly = true;
                }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new CspReportOnlyPermanentlyEnabledAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Single(diagnostics.Where(d => d.Id == "SWC002"));
    }

    [Fact]
    public async Task ReportsSwc002OnceForObjectInitializer()
    {
        const string source = """
            public sealed class Options
            {
                public bool UseCspReportOnly { get; set; }
            }

            public static class Program
            {
                public static Options Create() => new Options { UseCspReportOnly = true };
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new CspReportOnlyPermanentlyEnabledAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        // Must be reported exactly once (no duplicate from an initializer + assignment double registration).
        Assert.Single(diagnostics.Where(d => d.Id == "SWC002"));
    }

    [Fact]
    public async Task DoesNotReportSwc002WhenFalse()
    {
        const string source = """
            public sealed class Options
            {
                public bool UseCspReportOnly { get; set; }
            }

            public static class Program
            {
                public static void Configure(Options options)
                {
                    options.UseCspReportOnly = false;
                }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new CspReportOnlyPermanentlyEnabledAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC002");
    }
}
