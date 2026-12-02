using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC010: COEP <c>require-corp</c> while CORP is explicitly disabled or cleared.
/// </summary>
public sealed class CoepCorpConsistencyAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc010WhenCorpIsDisabled()
    {
        var diagnostics = await RunAsync(Source("options.CoepValue = \"require-corp\"; options.EnableCorp = false;"));

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC010"));
        Assert.Contains("require-corp", diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReportsSwc010WhenCorpValueIsCleared()
    {
        var diagnostics = await RunAsync(Source("options.CoepValue = \"require-corp\"; options.CorpValue = \"\";"));

        Assert.Single(diagnostics.Where(d => d.Id == "SWC010"));
    }

    [Fact]
    public async Task DoesNotReportSwc010WithDefaults()
    {
        var diagnostics = await RunAsync(Source("options.CoepValue = \"require-corp\";"));

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc010WhenCorpIsReEnabled()
    {
        var diagnostics = await RunAsync(
            Source("options.CoepValue = \"require-corp\"; options.EnableCorp = false; options.EnableCorp = true;"));

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc010ForCredentialless()
    {
        var diagnostics = await RunAsync(Source("options.CoepValue = \"credentialless\"; options.EnableCorp = false;"));

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc010ForUnrelatedProperty()
    {
        const string source = """
            public sealed class Options
            {
                public string CacheControlValue { get; set; } = "";
                public bool EnableCorp { get; set; }
            }

            public static class Program
            {
                public static void Configure(Options options)
                {
                    options.CacheControlValue = "require-corp";
                    options.EnableCorp = false;
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc010ForNonLiteralCoepValue()
    {
        const string source = """
            public sealed class Options
            {
                public string CoepValue { get; set; } = "";
                public bool EnableCorp { get; set; }
            }

            public static class Program
            {
                public static void Configure(Options options, string value)
                {
                    options.CoepValue = value;
                    options.EnableCorp = false;
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc010WhenCorpValueIsConfigured()
    {
        var diagnostics = await RunAsync(Source("options.CoepValue = \"require-corp\"; options.CorpValue = \"same-origin\";"));

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc010ForNonLiteralEnableCorp()
    {
        const string source = """
            public sealed class Options
            {
                public string CoepValue { get; set; } = "";
                public bool EnableCorp { get; set; }
            }

            public static class Program
            {
                public static void Configure(Options options, bool enableCorp)
                {
                    options.CoepValue = "require-corp";
                    options.EnableCorp = enableCorp;
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
    }

    private static string Source(string body) => $$"""
        public sealed class Options
        {
            public string CoepValue { get; set; } = "";
            public string CorpValue { get; set; } = "";
            public bool EnableCorp { get; set; }
        }

        public static class Program
        {
            public static void Configure(Options options)
            {
                {{body}}
            }
        }
        """;

    private static Task<ImmutableArray<Diagnostic>> RunAsync(string source)
        => AnalyzerTestHost.GetDiagnosticsAsync(
            new CoepCorpConsistencyAnalyzer(),
            source,
            TestContext.Current.CancellationToken);
}
