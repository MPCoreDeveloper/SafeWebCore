using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

using SafeWebCore.Analyzers;

namespace SafeWebCore.Analyzers.Tests;

/// <summary>
/// Pins every property of the six shipped diagnostic descriptors, so a changed id, title, message, category,
/// severity, description, help link or custom tag fails a test instead of silently changing the analyzer contract.
/// </summary>
public sealed class DiagnosticDescriptorsTests
{
    private const string Category = "SafeWebCore";

    [Fact]
    public void AnalyzerPackageMarkerExposesThePackageId()
    {
        Assert.Equal("SafeWebCore.Analyzers", AnalyzerPackageMarker.PackageId);
    }

    [Fact]
    public void Swc001DescriptorIsPinned()
    {
        var descriptor = Assert.Single(new RegistrationWithoutMiddlewareAnalyzer().SupportedDiagnostics);

        Assert.Equal("SWC001", descriptor.Id);
        Assert.Equal("SafeWebCore middleware is registered but not used", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            """SafeWebCore security headers are registered via '{0}' but 'UseNetSecureHeaders()' is never called in the application pipeline""",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "Calling AddNetSecureHeaders* registers services, but the middleware must also be added to the request pipeline using UseNetSecureHeaders(). Without it, no security headers will be emitted.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/getting-started.md", descriptor.HelpLinkUri);
        Assert.Contains("CompilationEnd", descriptor.CustomTags);
    }

    [Fact]
    public void Swc002DescriptorIsPinned()
    {
        var descriptor = Assert.Single(new CspReportOnlyPermanentlyEnabledAnalyzer().SupportedDiagnostics);

        Assert.Equal("SWC002", descriptor.Id);
        Assert.Equal("CSP is configured in report-only mode", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            "CSP is set to report-only mode (UseCspReportOnly = true). This means violations are reported but not blocked. Consider enforcing the policy for production.",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "Setting UseCspReportOnly to true is useful during rollout, but is frequently left on permanently. This results in CSP never actually protecting the application.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/advanced-configuration.md#csp-report-only-rollout", descriptor.HelpLinkUri);
        Assert.Contains("ReportOnly", descriptor.CustomTags);
    }

    [Fact]
    public void Swc003DescriptorIsPinned()
    {
        var descriptor = new RiskyCspPatternAnalyzer().SupportedDiagnostics.Single(d => d.Id == "SWC003");

        Assert.Equal("'unsafe-inline' used without nonce", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            "CSP directive contains 'unsafe-inline' without a nonce. This weakens the protection significantly.",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "Using 'unsafe-inline' without a nonce allows inline scripts/styles to execute without CSP protection.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.True(string.IsNullOrEmpty(descriptor.HelpLinkUri));
    }

    [Fact]
    public void Swc004DescriptorIsPinned()
    {
        var descriptor = new RiskyCspPatternAnalyzer().SupportedDiagnostics.Single(d => d.Id == "SWC004");

        Assert.Equal("Overly broad CSP source detected", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            """Broad or permissive CSP source detected: '{0}'. This may significantly reduce the effectiveness of your policy.""",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "Sources such as '*', 'https:', or 'unsafe-eval' are very permissive and often not recommended in strict policies.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.True(string.IsNullOrEmpty(descriptor.HelpLinkUri));
    }

    [Fact]
    public void Swc005DescriptorIsPinned()
    {
        var descriptor = Assert.Single(new HstsConfigurationAnalyzer().SupportedDiagnostics);

        Assert.Equal("SWC005", descriptor.Id);
        Assert.Equal("HSTS max-age is shorter than one year", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            "Strict-Transport-Security 'max-age' is {0} seconds, below the recommended minimum of one year (31536000 seconds)",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "A short HSTS max-age reduces protection against protocol-downgrade attacks and does not satisfy the one-year minimum required for HSTS preload.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md", descriptor.HelpLinkUri);
    }

    [Fact]
    public void Swc006DescriptorIsPinned()
    {
        var descriptor = Assert.Single(new CspObjectSrcAnalyzer().SupportedDiagnostics);

        Assert.Equal("SWC006", descriptor.Id);
        Assert.Equal("CSP object-src is not set to 'none'", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            "Content-Security-Policy 'object-src' is set to a permissive value; set object-src to 'none' unless legacy plugin content is required",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "object-src controls <object>, <embed> and <applet>. Unless you embed legacy plugin content, 'none' is recommended; Google CSP Evaluator flags a permissive object-src.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/csp-configuration.md", descriptor.HelpLinkUri);
    }

    [Fact]
    public void Swc007DescriptorIsPinned()
    {
        var descriptor = Assert.Single(new HstsIncludeSubDomainsAnalyzer().SupportedDiagnostics);

        Assert.Equal("SWC007", descriptor.Id);
        Assert.Equal("HSTS does not include subdomains", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            "Strict-Transport-Security does not include 'includeSubDomains', so subdomains stay unprotected and the policy is not eligible for HSTS preload",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "Without the includeSubDomains directive an HSTS policy only covers the exact host. Browsers and the HSTS preload list require includeSubDomains together with a max-age of at least one year.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md", descriptor.HelpLinkUri);
    }

    [Fact]
    public void Swc008DescriptorIsPinned()
    {
        var descriptor = Assert.Single(new CoopUnsafeNoneAnalyzer().SupportedDiagnostics);

        Assert.Equal("SWC008", descriptor.Id);
        Assert.Equal("Cross-Origin-Opener-Policy is set to 'unsafe-none'", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            "Cross-Origin-Opener-Policy is set to 'unsafe-none', which disables cross-origin isolation instead of protecting the browsing context",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "Cross-Origin-Opener-Policy 'unsafe-none' is the browser default and lets a cross-origin opener keep a window reference. Use 'same-origin' (or 'same-origin-allow-popups' for a deliberate popup flow) instead.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md", descriptor.HelpLinkUri);
    }

    [Fact]
    public void Swc009DescriptorIsPinned()
    {
        var descriptor = Assert.Single(new EmptyPermissionsPolicyAnalyzer().SupportedDiagnostics);

        Assert.Equal("SWC009", descriptor.Id);
        Assert.Equal("Permissions-Policy value is empty", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            "PermissionsPolicyValue is empty, so the emitted Permissions-Policy header restricts no browser feature; configure at least one directive or disable the header",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "An empty Permissions-Policy value still emits the header but denies nothing, which looks like a policy in a header scan while every feature stays available. Configure a directive such as 'camera=(), microphone=()' or set EnablePermissionsPolicy = false.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md", descriptor.HelpLinkUri);
    }

    [Fact]
    public void Swc010DescriptorIsPinned()
    {
        var descriptor = Assert.Single(new CoepCorpConsistencyAnalyzer().SupportedDiagnostics);

        Assert.Equal("SWC010", descriptor.Id);
        Assert.Equal("COEP requires a Cross-Origin-Resource-Policy", descriptor.Title.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(
            "Cross-Origin-Embedder-Policy is set to 'require-corp' but Cross-Origin-Resource-Policy (CORP) is disabled; cross-origin subresources without a CORP header will be blocked",
            descriptor.MessageFormat.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(Category, descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.True(descriptor.IsEnabledByDefault);
        Assert.Equal(
            "With COEP 'require-corp' every cross-origin subresource must opt in through a CORP header or CORS. Leaving CORP disabled makes the page fail to load those resources; enable CORP again or relax COEP to 'credentialless'.",
            descriptor.Description.ToString(CultureInfo.InvariantCulture));
        Assert.Equal("https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md", descriptor.HelpLinkUri);
    }

    [Fact]
    public void AllDescriptorsShareTheSafeWebCoreCategoryAndWarningSeverity()
    {
        DiagnosticAnalyzer[] analyzers =
        [
            new RegistrationWithoutMiddlewareAnalyzer(),
            new CspReportOnlyPermanentlyEnabledAnalyzer(),
            new RiskyCspPatternAnalyzer(),
            new HstsConfigurationAnalyzer(),
            new CspObjectSrcAnalyzer(),
            new HstsIncludeSubDomainsAnalyzer(),
            new CoopUnsafeNoneAnalyzer(),
            new EmptyPermissionsPolicyAnalyzer(),
            new CoepCorpConsistencyAnalyzer()
        ];

        var descriptors = analyzers.SelectMany(a => a.SupportedDiagnostics).ToArray();

        Assert.Equal(10, descriptors.Length);
        Assert.All(descriptors, d => Assert.Equal(Category, d.Category));
        Assert.All(descriptors, d => Assert.Equal(DiagnosticSeverity.Warning, d.DefaultSeverity));
        Assert.All(descriptors, d => Assert.True(d.IsEnabledByDefault));
        Assert.Equal(
            "SWC001,SWC002,SWC003,SWC004,SWC005,SWC006,SWC007,SWC008,SWC009,SWC010",
            string.Join(",", descriptors.Select(d => d.Id).OrderBy(id => id, StringComparer.Ordinal)));
    }
}
