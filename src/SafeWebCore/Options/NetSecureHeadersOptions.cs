using SafeWebCore.Abstractions;

namespace SafeWebCore.Options;

/// <summary>
/// Options for configuring the <c>NetSecureHeadersMiddleware</c>.
/// All headers default to secure values that target an A+ rating on securityheaders.com.
/// Disable individual headers by setting their <c>Enable*</c> property to <see langword="false"/>.
/// </summary>
public sealed class NetSecureHeadersOptions
{
    // ── Transport security ─────────────────────────────────────────────────

    /// <summary>Enables <c>Strict-Transport-Security</c> (HSTS). Default: <see langword="true"/>.</summary>
    public bool EnableHsts { get; set; } = true;

    /// <summary>
    /// When <see langword="true"/>, HSTS is only emitted for HTTPS requests, so the header is never
    /// sent over plain HTTP (where browsers ignore it and a reverse proxy may cache a confusing value).
    /// Default: <see langword="false"/> (preserves the historical always-emit behaviour).
    /// </summary>
    public bool EmitHstsOnlyOverHttps { get; set; }

    /// <summary>HSTS value. Default: <c>max-age=31536000; includeSubDomains; preload</c>.</summary>
    public string HstsValue { get; set; } = "max-age=31536000; includeSubDomains; preload";

    // ── Framing protection ─────────────────────────────────────────────────

    /// <summary>Enables <c>X-Frame-Options</c>. Default: <see langword="true"/>.</summary>
    public bool EnableXFrameOptions { get; set; } = true;

    /// <summary>X-Frame-Options value. Default: <c>DENY</c>.</summary>
    public string XFrameOptionsValue { get; set; } = "DENY";

    // ── MIME-type sniffing ─────────────────────────────────────────────────

    /// <summary>Enables <c>X-Content-Type-Options</c>. Default: <see langword="true"/>.</summary>
    public bool EnableXContentTypeOptions { get; set; } = true;

    /// <summary>X-Content-Type-Options value. Default: <c>nosniff</c>.</summary>
    public string XContentTypeOptionsValue { get; set; } = "nosniff";

    // ── Referrer ───────────────────────────────────────────────────────────

    /// <summary>Enables <c>Referrer-Policy</c>. Default: <see langword="true"/>.</summary>
    public bool EnableReferrerPolicy { get; set; } = true;

    /// <summary>Referrer-Policy value. Default: <c>strict-origin-when-cross-origin</c>.</summary>
    public string ReferrerPolicyValue { get; set; } = "strict-origin-when-cross-origin";

    // ── Permissions ────────────────────────────────────────────────────────

    /// <summary>Enables <c>Permissions-Policy</c>. Default: <see langword="true"/>.</summary>
    public bool EnablePermissionsPolicy { get; set; } = true;

    /// <summary>Permissions-Policy value. Default disables camera, microphone, and geolocation.</summary>
    public string PermissionsPolicyValue { get; set; } = "camera=(), microphone=(), geolocation=()";

    // ── Cross-Origin isolation ─────────────────────────────────────────────

    /// <summary>Enables <c>Cross-Origin-Embedder-Policy</c> (COEP). Default: <see langword="true"/>.</summary>
    public bool EnableCoep { get; set; } = true;

    /// <summary>COEP value. Default: <c>require-corp</c>.</summary>
    public string CoepValue { get; set; } = "require-corp";

    /// <summary>Enables <c>Cross-Origin-Opener-Policy</c> (COOP). Default: <see langword="true"/>.</summary>
    public bool EnableCoop { get; set; } = true;

    /// <summary>COOP value. Default: <c>same-origin</c>.</summary>
    public string CoopValue { get; set; } = "same-origin";

    /// <summary>Enables <c>Cross-Origin-Resource-Policy</c> (CORP). Default: <see langword="true"/>.</summary>
    public bool EnableCorp { get; set; } = true;

    /// <summary>CORP value. Default: <c>same-origin</c>.</summary>
    public string CorpValue { get; set; } = "same-origin";

    // ── DNS prefetch control ───────────────────────────────────────────────

    /// <summary>Enables <c>X-DNS-Prefetch-Control</c>. Default: <see langword="true"/>.</summary>
    public bool EnableXDnsPrefetchControl { get; set; } = true;

    /// <summary>X-DNS-Prefetch-Control value. Default: <c>off</c> (prevents DNS leak).</summary>
    public string XDnsPrefetchControlValue { get; set; } = "off";

    // ── Cross-domain policies ──────────────────────────────────────────────

    /// <summary>Enables <c>X-Permitted-Cross-Domain-Policies</c>. Default: <see langword="true"/>.</summary>
    public bool EnableXPermittedCrossDomainPolicies { get; set; } = true;

    /// <summary>X-Permitted-Cross-Domain-Policies value. Default: <c>none</c>.</summary>
    public string XPermittedCrossDomainPoliciesValue { get; set; } = "none";

    // ── Optional additional headers ───────────────────────────────────────

    /// <summary>Enables <c>Origin-Agent-Cluster</c>. Default: <see langword="false"/>.</summary>
    public bool EnableOriginAgentCluster { get; set; }

    /// <summary>Origin-Agent-Cluster value. Default: <c>?1</c>.</summary>
    public string OriginAgentClusterValue { get; set; } = "?1";

    /// <summary>Enables <c>X-Robots-Tag</c>. Default: <see langword="false"/>.</summary>
    public bool EnableXRobotsTag { get; set; }

    /// <summary>X-Robots-Tag value. Default: <c>noindex, nofollow</c>.</summary>
    public string XRobotsTagValue { get; set; } = "noindex, nofollow";

    /// <summary>Enables <c>Clear-Site-Data</c>. Default: <see langword="false"/>.</summary>
    public bool EnableClearSiteData { get; set; }

    /// <summary>Clear-Site-Data value. Default: <c>"cache", "cookies", "storage"</c>.</summary>
    public string ClearSiteDataValue { get; set; } = "\"cache\", \"cookies\", \"storage\"";

    // ── Server identity ────────────────────────────────────────────────────

    /// <summary>Removes the <c>Server</c> header to hide server technology. Default: <see langword="true"/>.</summary>
    public bool RemoveServerHeader { get; set; } = true;

    /// <summary>Removes the <c>X-Powered-By</c> header to reduce server technology fingerprinting. Default: <see langword="false"/> (Strict A+ enables it).</summary>
    public bool RemoveXPoweredBy { get; set; }

    // ── Network Error Logging ──────────────────────────────────────────────

    /// <summary>Enables <c>NEL</c> (Network Error Logging) header. Default: <see langword="false"/>.</summary>
    public bool EnableNel { get; set; }

    /// <summary>
    /// NEL header value (JSON object). When <see cref="EnableNel"/> is true and this is non-empty, the header is emitted.
    /// Example: <c>{"report_to":"default","max_age":2592000,"include_subdomains":true}</c>
    /// </summary>
    public string NelValue { get; set; } = string.Empty;

    // ── Content Security Policy ────────────────────────────────────────────

    /// <summary>Enables <c>Content-Security-Policy</c>. Default: <see langword="true"/>.</summary>
    public bool EnableCsp { get; set; } = true;

    /// <summary>
    /// Emits CSP in <c>Content-Security-Policy-Report-Only</c> mode instead of enforce mode.
    /// Default: <see langword="false"/>.
    /// </summary>
    public bool UseCspReportOnly { get; set; }

    /// <summary>CSP options. Configure via <see cref="Builder.CspBuilder"/> or assign directly.</summary>
    public CspOptions Csp { get; set; } = new();

    // ── Path-specific policies ──────────────────────────────────────────────

    /// <summary>
    /// Path-specific policy overrides applied when request paths match a configured prefix.
    /// Longest matching prefix wins.
    /// </summary>
    public List<PathPolicyOptions> PathPolicies { get; set; } = [];

    /// <summary>
    /// Additional response headers emitted as first-class configuration.
    /// Use this collection to support upcoming or non-standard headers without
    /// implementing custom <see cref="Abstractions.IHeaderPolicy"/> types.
    /// Default: empty.
    /// </summary>
    public List<AdditionalHeaderOptions> AdditionalHeaders { get; set; } = [];

    /// <summary>
    /// Reporting API endpoint groups emitted via the <c>Reporting-Endpoints</c>
    /// response header. Default: empty (header omitted).
    /// </summary>
    public List<ReportingEndpointOptions> ReportingEndpoints { get; set; } = [];

    // ── Extensibility ──────────────────────────────────────────────────────

    /// <summary>Custom header policies applied after the built-in headers.</summary>
    public List<IHeaderPolicy> CustomPolicies { get; set; } = [];

    /// <summary>
    /// Copies all property values from the specified preset into this instance.
    /// This is the official inheritance mechanism: start from an existing
    /// <see cref="NetSecureHeadersOptions"/> instance (for example the global options
    /// or a preset from <see cref="SafeWebCore.Presets.SecurePresets"/>) and then
    /// override only the values that should differ.
    /// </summary>
    /// <param name="preset">The source options to copy values from.</param>
    /// <remarks>
    /// Collection properties (<see cref="AdditionalHeaders"/>, <see cref="ReportingEndpoints"/>,
    /// <see cref="CustomPolicies"/>) and <see cref="PathPolicies"/> are assigned by reference.
    /// Use <see cref="Clone"/> when you need an independent copy that can be mutated safely.
    /// </remarks>
    public void ApplyPreset(NetSecureHeadersOptions preset)
    {
        ArgumentNullException.ThrowIfNull(preset);

        EnableHsts = preset.EnableHsts;
        EmitHstsOnlyOverHttps = preset.EmitHstsOnlyOverHttps;
        HstsValue = preset.HstsValue;
        EnableXFrameOptions = preset.EnableXFrameOptions;
        XFrameOptionsValue = preset.XFrameOptionsValue;
        EnableXContentTypeOptions = preset.EnableXContentTypeOptions;
        XContentTypeOptionsValue = preset.XContentTypeOptionsValue;
        EnableReferrerPolicy = preset.EnableReferrerPolicy;
        ReferrerPolicyValue = preset.ReferrerPolicyValue;
        EnablePermissionsPolicy = preset.EnablePermissionsPolicy;
        PermissionsPolicyValue = preset.PermissionsPolicyValue;
        EnableCoep = preset.EnableCoep;
        CoepValue = preset.CoepValue;
        EnableCoop = preset.EnableCoop;
        CoopValue = preset.CoopValue;
        EnableCorp = preset.EnableCorp;
        CorpValue = preset.CorpValue;
        EnableXDnsPrefetchControl = preset.EnableXDnsPrefetchControl;
        XDnsPrefetchControlValue = preset.XDnsPrefetchControlValue;
        EnableXPermittedCrossDomainPolicies = preset.EnableXPermittedCrossDomainPolicies;
        XPermittedCrossDomainPoliciesValue = preset.XPermittedCrossDomainPoliciesValue;
        EnableOriginAgentCluster = preset.EnableOriginAgentCluster;
        OriginAgentClusterValue = preset.OriginAgentClusterValue;
        EnableXRobotsTag = preset.EnableXRobotsTag;
        XRobotsTagValue = preset.XRobotsTagValue;
        EnableClearSiteData = preset.EnableClearSiteData;
        ClearSiteDataValue = preset.ClearSiteDataValue;
        RemoveServerHeader = preset.RemoveServerHeader;
        RemoveXPoweredBy = preset.RemoveXPoweredBy;
        EnableNel = preset.EnableNel;
        NelValue = preset.NelValue;
        EnableCsp = preset.EnableCsp;
        UseCspReportOnly = preset.UseCspReportOnly;
        Csp = preset.Csp is null ? new() : preset.Csp with { };
        PathPolicies = [.. preset.PathPolicies];
        AdditionalHeaders = [.. preset.AdditionalHeaders];
        ReportingEndpoints = [.. preset.ReportingEndpoints];
        CustomPolicies = [.. preset.CustomPolicies];
    }

    /// <summary>
    /// Creates an independent copy of this options instance.
    /// The copy is a deep clone of all scalar values and a shallow copy of the
    /// collection properties (<see cref="AdditionalHeaders"/>, <see cref="PathPolicies"/>,
    /// <see cref="ReportingEndpoints"/>, <see cref="CustomPolicies"/>).
    /// </summary>
    /// <returns>A new <see cref="NetSecureHeadersOptions"/> with the same values as this instance.</returns>
    public NetSecureHeadersOptions Clone()
    {
        var clone = new NetSecureHeadersOptions();
        clone.ApplyPreset(this);
        return clone;
    }
}
