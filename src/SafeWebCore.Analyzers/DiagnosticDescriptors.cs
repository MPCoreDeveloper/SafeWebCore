using Microsoft.CodeAnalysis;

namespace SafeWebCore.Analyzers;

/// <summary>
/// Diagnostic descriptors for SafeWebCore analyzers.
/// </summary>
internal static class DiagnosticDescriptors
{
    private const string Category = "SafeWebCore";

    /// <summary>
    /// SWC001: Registration methods were called but UseNetSecureHeaders was never invoked.
    /// </summary>
    public static DiagnosticDescriptor RegistrationWithoutMiddleware => new(
        id: "SWC001",
        title: "SafeWebCore middleware is registered but not used",
        messageFormat: "SafeWebCore security headers are registered via '{0}' but 'UseNetSecureHeaders()' is never called in the application pipeline",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Calling AddNetSecureHeaders* registers services, but the middleware must also be added to the request pipeline using UseNetSecureHeaders(). Without it, no security headers will be emitted.",
        helpLinkUri: "https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/getting-started.md",
        customTags: "CompilationEnd");

    /// <summary>
    /// SWC002: UseCspReportOnly is set to true (often left permanently, causing no enforcement).
    /// </summary>
    public static DiagnosticDescriptor CspReportOnlyPermanentlyEnabled => new(
        id: "SWC002",
        title: "CSP is configured in report-only mode",
        messageFormat: "CSP is set to report-only mode (UseCspReportOnly = true). This means violations are reported but not blocked. Consider enforcing the policy for production.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Setting UseCspReportOnly to true is useful during rollout, but is frequently left on permanently. This results in CSP never actually protecting the application.",
        helpLinkUri: "https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/advanced-configuration.md#csp-report-only-rollout",
        customTags: "ReportOnly");

    /// <summary>
    /// SWC003: 'unsafe-inline' used without a nonce.
    /// </summary>
    public static DiagnosticDescriptor UnsafeInlineWithoutNonce => new(
        id: "SWC003",
        title: "'unsafe-inline' used without nonce",
        messageFormat: "CSP directive contains 'unsafe-inline' without a nonce. This weakens the protection significantly.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Using 'unsafe-inline' without a nonce allows inline scripts/styles to execute without CSP protection.");

    /// <summary>
    /// SWC004: Overly broad CSP source detected (e.g. '*', bare https:, unsafe-eval).
    /// </summary>
    public static DiagnosticDescriptor BroadCspSource => new(
        id: "SWC004",
        title: "Overly broad CSP source detected",
        messageFormat: "Broad or permissive CSP source detected: '{0}'. This may significantly reduce the effectiveness of your policy.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Sources such as '*', 'https:', or 'unsafe-eval' are very permissive and often not recommended in strict policies.");

    /// <summary>
    /// SWC005: HSTS max-age is shorter than one year.
    /// </summary>
    public static DiagnosticDescriptor HstsMaxAgeTooShort => new(
        id: "SWC005",
        title: "HSTS max-age is shorter than one year",
        messageFormat: "Strict-Transport-Security 'max-age' is {0} seconds, below the recommended minimum of one year (31536000 seconds)",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A short HSTS max-age reduces protection against protocol-downgrade attacks and does not satisfy the one-year minimum required for HSTS preload.",
        helpLinkUri: "https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md");

    /// <summary>
    /// SWC006: CSP object-src is set to a permissive value instead of 'none'.
    /// </summary>
    public static DiagnosticDescriptor CspObjectSrcNotNone => new(
        id: "SWC006",
        title: "CSP object-src is not set to 'none'",
        messageFormat: "Content-Security-Policy 'object-src' is set to a permissive value; set object-src to 'none' unless legacy plugin content is required",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "object-src controls <object>, <embed> and <applet>. Unless you embed legacy plugin content, 'none' is recommended; Google CSP Evaluator flags a permissive object-src.",
        helpLinkUri: "https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/csp-configuration.md");

    /// <summary>
    /// SWC007: The HSTS value does not include the <c>includeSubDomains</c> directive.
    /// </summary>
    public static DiagnosticDescriptor HstsWithoutIncludeSubDomains => new(
        id: "SWC007",
        title: "HSTS does not include subdomains",
        messageFormat: "Strict-Transport-Security does not include 'includeSubDomains', so subdomains stay unprotected and the policy is not eligible for HSTS preload",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Without the includeSubDomains directive an HSTS policy only covers the exact host. Browsers and the HSTS preload list require includeSubDomains together with a max-age of at least one year.",
        helpLinkUri: "https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md");

    /// <summary>
    /// SWC008: <c>Cross-Origin-Opener-Policy</c> is explicitly set to the permissive <c>unsafe-none</c>.
    /// </summary>
    public static DiagnosticDescriptor CoopUnsafeNone => new(
        id: "SWC008",
        title: "Cross-Origin-Opener-Policy is set to 'unsafe-none'",
        messageFormat: "Cross-Origin-Opener-Policy is set to 'unsafe-none', which disables cross-origin isolation instead of protecting the browsing context",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Cross-Origin-Opener-Policy 'unsafe-none' is the browser default and lets a cross-origin opener keep a window reference. Use 'same-origin' (or 'same-origin-allow-popups' for a deliberate popup flow) instead.",
        helpLinkUri: "https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md");

    /// <summary>
    /// SWC009: <c>PermissionsPolicyValue</c> is assigned an empty or whitespace value.
    /// </summary>
    public static DiagnosticDescriptor EmptyPermissionsPolicy => new(
        id: "SWC009",
        title: "Permissions-Policy value is empty",
        messageFormat: "PermissionsPolicyValue is empty, so the emitted Permissions-Policy header restricts no browser feature; configure at least one directive or disable the header",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An empty Permissions-Policy value still emits the header but denies nothing, which looks like a policy in a header scan while every feature stays available. Configure a directive such as 'camera=(), microphone=()' or set EnablePermissionsPolicy = false.",
        helpLinkUri: "https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md");

    /// <summary>
    /// SWC010: Cross-Origin-Embedder-Policy requires CORP while Cross-Origin-Resource-Policy is explicitly disabled.
    /// </summary>
    public static DiagnosticDescriptor CoepRequiresCorp => new(
        id: "SWC010",
        title: "COEP requires a Cross-Origin-Resource-Policy",
        messageFormat: "Cross-Origin-Embedder-Policy is set to 'require-corp' but Cross-Origin-Resource-Policy (CORP) is disabled; cross-origin subresources without a CORP header will be blocked",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "With COEP 'require-corp' every cross-origin subresource must opt in through a CORP header or CORS. Leaving CORP disabled makes the page fail to load those resources; enable CORP again or relax COEP to 'credentialless'.",
        helpLinkUri: "https://github.com/MPCoreDeveloper/SafeWebCore/blob/master/docs/security-headers.md");
}
