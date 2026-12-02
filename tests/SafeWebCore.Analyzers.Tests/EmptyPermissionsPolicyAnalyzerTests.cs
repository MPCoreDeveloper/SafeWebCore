using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC009: an empty or whitespace <c>PermissionsPolicyValue</c>.
/// </summary>
public sealed class EmptyPermissionsPolicyAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc009ForEmptyValue()
    {
        var diagnostics = await RunAsync(AssignmentSource(string.Empty));

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC009"));
        Assert.Contains("PermissionsPolicyValue", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReportsSwc009ForWhitespaceValue()
    {
        var diagnostics = await RunAsync(AssignmentSource("   "));

        Assert.Single(diagnostics.Where(d => d.Id == "SWC009"));
    }

    [Fact]
    public async Task DoesNotReportSwc009ForConfiguredDirectives()
    {
        var diagnostics = await RunAsync(AssignmentSource("camera=(), microphone=(), geolocation=()"));

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC009");
    }

    [Fact]
    public async Task DoesNotReportSwc009ForUnrelatedProperty()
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
                    options.ReferrerPolicyValue = "";
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DoesNotReportSwc009ForNonLiteralAssignment()
    {
        const string source = """
            public sealed class Options
            {
                public string PermissionsPolicyValue { get; set; } = "";
            }

            public static class Program
            {
                public static void Configure(Options options, string value)
                {
                    options.PermissionsPolicyValue = value;
                }
            }
            """;

        var diagnostics = await RunAsync(source);

        Assert.Empty(diagnostics);
    }

    private static string AssignmentSource(string value) => $$"""
        public sealed class Options
        {
            public string PermissionsPolicyValue { get; set; } = "";
        }

        public static class Program
        {
            public static void Configure(Options options)
            {
                options.PermissionsPolicyValue = "{{value}}";
            }
        }
        """;

    private static Task<ImmutableArray<Diagnostic>> RunAsync(string source)
        => AnalyzerTestHost.GetDiagnosticsAsync(
            new EmptyPermissionsPolicyAnalyzer(),
            source,
            TestContext.Current.CancellationToken);
}
