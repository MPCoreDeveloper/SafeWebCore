using SafeWebCore.Builder;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins the Permissions-Policy token for every feature that shipped with 1.10.0, so a renamed token
/// or a mismatched enum value fails a test instead of silently emitting the wrong header entry.
/// </summary>
public sealed class PermissionsFeatureTokenTests
{
    [Theory]
    [InlineData(PermissionsFeature.Bluetooth, "bluetooth")]
    [InlineData(PermissionsFeature.BrowsingTopics, "browsing-topics")]
    [InlineData(PermissionsFeature.ClipboardRead, "clipboard-read")]
    [InlineData(PermissionsFeature.ClipboardWrite, "clipboard-write")]
    [InlineData(PermissionsFeature.ComputePressure, "compute-pressure")]
    [InlineData(PermissionsFeature.Gamepad, "gamepad")]
    [InlineData(PermissionsFeature.IdentityCredentialsGet, "identity-credentials-get")]
    [InlineData(PermissionsFeature.KeyboardMap, "keyboard-map")]
    [InlineData(PermissionsFeature.LocalFonts, "local-fonts")]
    [InlineData(PermissionsFeature.OtpCredentials, "otp-credentials")]
    [InlineData(PermissionsFeature.SpeakerSelection, "speaker-selection")]
    [InlineData(PermissionsFeature.StorageAccess, "storage-access")]
    [InlineData(PermissionsFeature.WindowManagement, "window-management")]
    [InlineData(PermissionsFeature.AttributionReporting, "attribution-reporting")]
    [InlineData(PermissionsFeature.PrivateStateTokenIssuance, "private-state-token-issuance")]
    [InlineData(PermissionsFeature.PrivateStateTokenRedemption, "private-state-token-redemption")]
    public void NewFeatureTokenIsEmittedInTheHeader(PermissionsFeature feature, string token)
    {
        var header = new PermissionsPolicyBuilder().Disable(feature).Build();

        Assert.Equal(token + "=()", header);
    }

    [Fact]
    public void EveryFeatureProducesADistinctToken()
    {
        var features = Enum.GetValues<PermissionsFeature>();

        var tokens = features
            .Select(feature => new PermissionsPolicyBuilder().Disable(feature).Build())
            .ToArray();

        Assert.Equal(features.Length, tokens.Distinct(StringComparer.Ordinal).Count());
    }
}
