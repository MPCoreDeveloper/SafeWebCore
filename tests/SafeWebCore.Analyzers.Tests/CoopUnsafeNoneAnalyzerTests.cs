using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC008: <c>Cross-Origin-Opener-Policy</c> explicitly set to <c>unsafe-none</c>, through the
/// options property and the fluent builder.
/// </summary>
public sealed class CoopUnsafeNoneAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc008ForUnsafeNoneAssignment()
    {
        var diagnostics = await RunAsync(AssignmentSource("unsafe-none"));

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC008"));
        Assert.Contains("unsafe-none", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReportsSwc008CaseInsensitively()
    {
        var diagnostics = await RunAsync(AssignmentSource("Unsafe-None"));

        Assert.Single(diagnostics.Where(d => d.Id == "SWC008"));
    }

    [Fact]
    public async Task DoesNotReportSwc008ForSameOrigin()
    {
        var diagnostics = await RunAsync(AssignmentSource("same-origin"));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC008");
    }

    [Fact]
    public async Task DoesNotReportSwc008ForUnrelatedProperty()
    {
        const string source = """
            public sealed class Options
            {
                public string ReferrerPolicyValue { get; set; } = "";
            }

            public static class Program
            {
                public static void Configure(Options options)
                {
                    options.ReferrerPolicyValue = "unsafe-none";
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task ReportsSwc008ForFluentBuilderCall()
    {
        const string source = """
            public sealed class Builder
            {
                public Builder CoopUnsafeNone() => this;
            }

            public static class Program
            {
                public static void Configure(Builder builder)
                {
                    builder.CoopUnsafeNone();
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Single(diagnostics.Where(d => d.Id == "SWC008"));
    }

    [Fact]
    public async Task DoesNotReportSwc008ForOtherFluentCall()
    {
        const string source = """
            public sealed class Builder
            {
                public Builder CoopSameOrigin() => this;
            }

            public static class Program
            {
                public static void Configure(Builder builder)
                {
                    builder.CoopSameOrigin();
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
    }

    private static string AssignmentSource(string value) => $$"""
        public sealed class Options
        {
            public string CoopValue { get; set; } = "";
        }

        public static class Program
        {
            public static void Configure(Options options)
            {
                options.CoopValue = "{{value}}";
            }
        }
        """;

    private static Task<ImmutableArray<Diagnostic>> RunAsync(string source)
        => AnalyzerTestHost.GetDiagnosticsAsync(
            new CoopUnsafeNoneAnalyzer(),
            source,
            TestContext.Current.CancellationToken);
}
