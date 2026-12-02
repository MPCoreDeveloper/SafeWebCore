using System.Globalization;
using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Tests for SWC001: registration without <c>UseNetSecureHeaders()</c>.
/// </summary>
public sealed class RegistrationWithoutMiddlewareAnalyzerTests
{
    [Fact]
    public async Task ReportsSwc001WhenMiddlewareIsMissing()
    {
        const string source = """
            public static class Program
            {
                public static void Configure()
                {
                    var builder = new object();
                    AddNetSecureHeadersStrictAPlus(builder);
                }

                private static void AddNetSecureHeadersStrictAPlus(object builder) { }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new RegistrationWithoutMiddlewareAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC001"));
        Assert.Contains("AddNetSecureHeadersStrictAPlus", diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task DoesNotReportSwc001WhenMiddlewareIsRegistered()
    {
        const string source = """
            public static class Program
            {
                public static void Configure()
                {
                    AddNetSecureHeadersStrictAPlus();
                    UseNetSecureHeaders();
                }

                private static void AddNetSecureHeadersStrictAPlus() { }
                private static void UseNetSecureHeaders() { }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new RegistrationWithoutMiddlewareAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        Assert.DoesNotContain(diagnostics, d => d.Id == "SWC001");
    }

    [Theory]
    [InlineData("AddNetSecureHeaders")]
    [InlineData("AddNetSecureHeadersStrictAPlus")]
    [InlineData("AddNetSecureHeadersFromConfiguration")]
    [InlineData("AddNetSecureHeadersApiPreset")]
    [InlineData("AddNetSecureHeadersMvcPreset")]
    [InlineData("AddNetSecureHeadersBlazorPreset")]
    [InlineData("AddNetSecureHeadersBlazorWebSocketPreset")]
    [InlineData("AddNetSecureHeadersSpaReverseProxyPreset")]
    [InlineData("AddNetSecureHeadersSwagger")]
    [InlineData("AddNetSecureHeadersReverseProxyPreset")]
    [InlineData("AddNetSecureHeadersForEnvironment")]
    [InlineData("AddNetSecureHeadersStrictAPlusForEnvironment")]
    public async Task ReportsSwc001ForEveryRegistrationMethod(string methodName)
    {
        var source = $$"""
            public static class Program
            {
                public static void Configure()
                {
                    {{methodName}}();
                }

                private static void {{methodName}}() { }
            }
            """;

        var diagnostics = await AnalyzerTestHost.GetDiagnosticsAsync(
            new RegistrationWithoutMiddlewareAnalyzer(),
            source,
            TestContext.Current.CancellationToken);

        var diagnostic = Assert.Single(diagnostics.Where(d => d.Id == "SWC001"));
        Assert.Contains(methodName, diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}
