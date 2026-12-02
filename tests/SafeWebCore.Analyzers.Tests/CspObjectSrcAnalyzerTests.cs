using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC006: CSP object-src set to a permissive value.
/// </summary>
public sealed class CspObjectSrcAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc006ForPermissivePropertyAssignment()
    {
        const string source = """
            public sealed class CspOptionsLike
            {
                public string ObjectSrc { get; set; } = "";
            }

            public static class Program
            {
                public static void Configure(CspOptionsLike csp)
                {
                    csp.ObjectSrc = "'self'";
                }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new CspObjectSrcAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Single(diagnostics.Where(d => d.Id == "SWC006"));
    }

    [Fact]
    public async Task ReportsSwc006ForPermissiveBuilderCall()
    {
        const string source = """
            public sealed class CspBuilderLike
            {
                public CspBuilderLike ObjectSrc(string value) => this;
            }

            public static class Program
            {
                public static void Configure()
                {
                    _ = new CspBuilderLike().ObjectSrc("'self'");
                }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new CspObjectSrcAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Single(diagnostics.Where(d => d.Id == "SWC006"));
    }

    [Fact]
    public async Task DoesNotReportSwc006ForNone()
    {
        const string source = """
            public sealed class CspOptionsLike
            {
                public string ObjectSrc { get; set; } = "";
            }

            public static class Program
            {
                public static void Configure(CspOptionsLike csp)
                {
                    csp.ObjectSrc = "'none'";
                }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new CspObjectSrcAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc006ForNoneBuilderCall()
    {
        const string source = """
            public sealed class CspBuilderLike
            {
                public CspBuilderLike ObjectSrc(string value) => this;
            }

            public static class Program
            {
                public static void Configure()
                {
                    _ = new CspBuilderLike().ObjectSrc("'none'");
                }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new CspObjectSrcAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.Empty(diagnostics);
    }
}
