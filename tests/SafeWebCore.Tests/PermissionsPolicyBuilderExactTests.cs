using SafeWebCore.Builder;

namespace SafeWebCore.Tests;

/// <summary>
/// Pins every <see cref="PermissionsFeature"/> token and the allow-list normalisation of the
/// <see cref="PermissionsPolicyBuilder"/>.
/// </summary>
public sealed class PermissionsPolicyBuilderExactTests
{
    [Fact]
    public void EveryFeatureMapsToItsToken()
    {
        Dictionary<PermissionsFeature, string> expected = new()
        {
            [PermissionsFeature.Accelerometer] = "accelerometer",
            [PermissionsFeature.AmbientLightSensor] = "ambient-light-sensor",
            [PermissionsFeature.Autoplay] = "autoplay",
            [PermissionsFeature.Battery] = "battery",
            [PermissionsFeature.Camera] = "camera",
            [PermissionsFeature.CrossOriginIsolated] = "cross-origin-isolated",
            [PermissionsFeature.DisplayCapture] = "display-capture",
            [PermissionsFeature.DocumentDomain] = "document-domain",
            [PermissionsFeature.EncryptedMedia] = "encrypted-media",
            [PermissionsFeature.ExecutionWhileNotRendered] = "execution-while-not-rendered",
            [PermissionsFeature.ExecutionWhileOutOfViewport] = "execution-while-out-of-viewport",
            [PermissionsFeature.Fullscreen] = "fullscreen",
            [PermissionsFeature.Geolocation] = "geolocation",
            [PermissionsFeature.Gyroscope] = "gyroscope",
            [PermissionsFeature.Hid] = "hid",
            [PermissionsFeature.IdleDetection] = "idle-detection",
            [PermissionsFeature.Magnetometer] = "magnetometer",
            [PermissionsFeature.Microphone] = "microphone",
            [PermissionsFeature.Midi] = "midi",
            [PermissionsFeature.NavigationOverride] = "navigation-override",
            [PermissionsFeature.Payment] = "payment",
            [PermissionsFeature.PictureInPicture] = "picture-in-picture",
            [PermissionsFeature.PublickeyCredentialsGet] = "publickey-credentials-get",
            [PermissionsFeature.ScreenWakeLock] = "screen-wake-lock",
            [PermissionsFeature.Serial] = "serial",
            [PermissionsFeature.SyncXhr] = "sync-xhr",
            [PermissionsFeature.Usb] = "usb",
            [PermissionsFeature.WebShare] = "web-share",
            [PermissionsFeature.XrSpatialTracking] = "xr-spatial-tracking",
        };

        foreach (var (feature, token) in expected)
        {
            Assert.Equal($"{token}=()", new PermissionsPolicyBuilder().Disable(feature).Build());
        }
    }

    [Fact]
    public void AllowBuildsSpaceSeparatedNormalizedList()
    {
        var built = new PermissionsPolicyBuilder()
            .Allow(PermissionsFeature.Microphone, "self", "https://voice.example.com", "*")
            .Build();

        Assert.Equal("microphone=(self \"https://voice.example.com\" *)", built);
    }

    [Fact]
    public void AllowTrimsAndSkipsBlankEntries()
    {
        var built = new PermissionsPolicyBuilder()
            .Allow(PermissionsFeature.Camera, "  https://cam.example.com  ", "", "   ")
            .Build();

        Assert.Equal("camera=(\"https://cam.example.com\")", built);
    }

    [Fact]
    public void AllowKeepsAlreadyQuotedEntries()
    {
        var built = new PermissionsPolicyBuilder()
            .Allow(PermissionsFeature.Camera, "\"https://cam.example.com\"")
            .Build();

        Assert.Equal("camera=(\"https://cam.example.com\")", built);
    }

    [Fact]
    public void AllowRejectsNullAllowList()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new PermissionsPolicyBuilder().Allow(PermissionsFeature.Camera, null!);
        });
    }

    [Fact]
    public void LaterRuleForTheSameFeatureWins()
    {
        var built = new PermissionsPolicyBuilder()
            .Disable(PermissionsFeature.Camera)
            .AllowSelf(PermissionsFeature.Camera)
            .Build();

        Assert.Equal("camera=(self)", built);
    }

    [Fact]
    public void MultipleRulesAreCommaSeparated()
    {
        var built = new PermissionsPolicyBuilder()
            .Disable(PermissionsFeature.Camera)
            .AllowSelf(PermissionsFeature.Geolocation)
            .Build();

        Assert.Contains("camera=()", built);
        Assert.Contains("geolocation=(self)", built);
        Assert.Contains(", ", built);
    }
}
