using System.Text.Json;
using System.Text.Json.Nodes;
using SafeWebCore.Infrastructure;
using SafeWebCore.Metadata;
using SafeWebCore.Options;
using ExtOptions = Microsoft.Extensions.Options.Options;

namespace SafeWebCore.Tests;

/// <summary>
/// Snapshot tests for <see cref="NetSecureHeadersDiagnosticsService"/> that pin every header the preview
/// advertises, the NEL/Reporting-Endpoints gates, the removal markers, the warnings and path normalisation.
/// </summary>
public sealed class NetSecureHeadersDiagnosticsServiceTests
{
    private static readonly JsonSerializerOptions WebOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public void SnapshotIncludesEveryStandardHeader()
    {
        var headers = Headers(CreateSnapshot(AllStandardHeadersEnabled()));

        string[] expected =
        [
            HeaderNames.StrictTransportSecurity,
            HeaderNames.XFrameOptions,
            HeaderNames.XContentTypeOptions,
            HeaderNames.ReferrerPolicy,
            HeaderNames.PermissionsPolicy,
            HeaderNames.CrossOriginEmbedderPolicy,
            HeaderNames.CrossOriginOpenerPolicy,
            HeaderNames.CrossOriginResourcePolicy,
            HeaderNames.XDnsPrefetchControl,
            HeaderNames.XPermittedCrossDomainPolicies,
            HeaderNames.OriginAgentCluster,
            HeaderNames.XRobotsTag,
            HeaderNames.ClearSiteData,
            HeaderNames.ContentSecurityPolicy
        ];

        foreach (var name in expected)
        {
            Assert.True(headers.ContainsKey(name), $"Expected preview header '{name}'.");
        }
    }

    [Fact]
    public void CspDisabledOmitsBothCspHeaders()
    {
        var options = AllStandardHeadersEnabled();
        options.EnableCsp = false;

        var headers = Headers(CreateSnapshot(options));

        Assert.False(headers.ContainsKey(HeaderNames.ContentSecurityPolicy));
        Assert.False(headers.ContainsKey(HeaderNames.ContentSecurityPolicyReportOnly));
    }

    [Fact]
    public void GlobalReportOnlyUsesTheReportOnlyHeader()
    {
        var options = AllStandardHeadersEnabled();
        options.UseCspReportOnly = true;

        var headers = Headers(CreateSnapshot(options));

        Assert.True(headers.ContainsKey(HeaderNames.ContentSecurityPolicyReportOnly));
        Assert.False(headers.ContainsKey(HeaderNames.ContentSecurityPolicy));
    }

    [Fact]
    public void NelHeaderEmittedWhenEnabledWithValue()
    {
        var options = AllStandardHeadersEnabled();
        options.EnableNel = true;
        options.NelValue = """{"report_to":"default"}""";

        var headers = Headers(CreateSnapshot(options));

        Assert.Equal("""{"report_to":"default"}""", headers[HeaderNames.NetworkErrorLogging]!.GetValue<string>());
    }

    [Fact]
    public void NelHeaderOmittedWhenDisabled()
    {
        var options = AllStandardHeadersEnabled();
        options.EnableNel = false;
        options.NelValue = """{"report_to":"default"}""";

        Assert.False(Headers(CreateSnapshot(options)).ContainsKey(HeaderNames.NetworkErrorLogging));
    }

    [Fact]
    public void NelHeaderOmittedWhenValueIsBlank()
    {
        var options = AllStandardHeadersEnabled();
        options.EnableNel = true;
        options.NelValue = "   ";

        Assert.False(Headers(CreateSnapshot(options)).ContainsKey(HeaderNames.NetworkErrorLogging));
    }

    [Fact]
    public void ReportingEndpointsHeaderEmittedWhenConfigured()
    {
        var options = AllStandardHeadersEnabled();
        options.ReportingEndpoints.Add(new ReportingEndpointOptions
        {
            Group = "default",
            Url = "https://example.com/reports"
        });

        var headers = Headers(CreateSnapshot(options));

        Assert.Equal("default=\"https://example.com/reports\"", headers[HeaderNames.ReportingEndpoints]!.GetValue<string>());
    }

    [Fact]
    public void ServerAndPoweredByRemovalMarkersFollowTheFlags()
    {
        var options = AllStandardHeadersEnabled();
        options.RemoveServerHeader = true;
        options.RemoveXPoweredBy = false;
        var headers = Headers(CreateSnapshot(options));
        Assert.Equal("(removed on response start)", headers[HeaderNames.Server]!.GetValue<string>());
        Assert.False(headers.ContainsKey(HeaderNames.XPoweredBy));

        options.RemoveServerHeader = false;
        options.RemoveXPoweredBy = true;
        headers = Headers(CreateSnapshot(options));
        Assert.False(headers.ContainsKey(HeaderNames.Server));
        Assert.Equal("(removed on response start)", headers[HeaderNames.XPoweredBy]!.GetValue<string>());
    }

    [Fact]
    public void DefaultModeAndPathNormalisation()
    {
        var snapshot = CreateSnapshot(AllStandardHeadersEnabled(), path: "api/orders");

        Assert.Equal("/api/orders", snapshot["path"]!.GetValue<string>());
        Assert.Equal("Default", snapshot["effectiveCspModeOverride"]!.GetValue<string>());
        Assert.True(snapshot["usesGlobalPolicy"]!.GetValue<bool>());
        Assert.Null(snapshot["matchedPathPolicy"]);
    }

    [Fact]
    public void PathPolicyReportOnlyAndRemovalWarningsAreEmitted()
    {
        var options = AllStandardHeadersEnabled();
        options.PathPolicies.Add(new PathPolicyOptions
        {
            PathPrefix = "/api",
            Options = new NetSecureHeadersOptions { UseCspReportOnly = true }
        });

        var snapshot = CreateSnapshot(options, path: "/api/orders");

        Assert.Equal("/api", snapshot["matchedPathPolicy"]!.GetValue<string>());
        Assert.False(snapshot["usesGlobalPolicy"]!.GetValue<bool>());
        Assert.True(snapshot["useCspReportOnly"]!.GetValue<bool>());

        var configured = snapshot["configuredPathPolicies"]!.AsArray().Select(node => node!.GetValue<string>()).ToArray();
        Assert.Contains("/api", configured);

        var warnings = Warnings(snapshot);
        Assert.Contains(warnings, warning => warning.Contains("Path policy '/api'", StringComparison.Ordinal));
        Assert.Contains(warnings, warning => warning.Contains("report-only", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(warnings, warning => warning.Contains("OnStarting", StringComparison.Ordinal));
    }

    [Fact]
    public void EndpointEnforceOverrideReportsModeAndWarning()
    {
        var snapshot = CreateSnapshot(AllStandardHeadersEnabled(), path: "/orders", mode: CspEndpointMode.Enforce);

        Assert.Equal("Enforce", snapshot["effectiveCspModeOverride"]!.GetValue<string>());
        Assert.Contains(Warnings(snapshot), warning => warning.Contains("forcing enforcement", StringComparison.OrdinalIgnoreCase));
    }

    private static NetSecureHeadersOptions AllStandardHeadersEnabled() => new()
    {
        EnableHsts = true,
        EnableXFrameOptions = true,
        EnableXContentTypeOptions = true,
        EnableReferrerPolicy = true,
        EnablePermissionsPolicy = true,
        EnableCoep = true,
        EnableCoop = true,
        EnableCorp = true,
        EnableXDnsPrefetchControl = true,
        EnableXPermittedCrossDomainPolicies = true,
        EnableOriginAgentCluster = true,
        EnableXRobotsTag = true,
        EnableClearSiteData = true,
        EnableCsp = true,
        RemoveServerHeader = false,
        RemoveXPoweredBy = false
    };

    private static JsonObject CreateSnapshot(NetSecureHeadersOptions options, string? path = null, CspEndpointMode? mode = null)
    {
        var service = new NetSecureHeadersDiagnosticsService(ExtOptions.Create(options));
        var snapshot = service.CreateSnapshot(path, mode);
        return JsonSerializer.SerializeToNode(snapshot, WebOptions)!.AsObject();
    }

    private static JsonObject Headers(JsonObject snapshot) => snapshot["headers"]!.AsObject();

    private static string[] Warnings(JsonObject snapshot)
        => snapshot["warnings"]!.AsArray().Select(node => node!.GetValue<string>()).ToArray();
}
