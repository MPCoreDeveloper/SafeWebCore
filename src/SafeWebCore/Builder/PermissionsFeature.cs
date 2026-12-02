namespace SafeWebCore.Builder;

/// <summary>
/// Typed feature names for the <c>Permissions-Policy</c> header.
/// </summary>
public enum PermissionsFeature
{
    /// <summary><c>accelerometer</c> feature.</summary>
    Accelerometer,
    /// <summary><c>ambient-light-sensor</c> feature.</summary>
    AmbientLightSensor,
    /// <summary><c>autoplay</c> feature.</summary>
    Autoplay,
    /// <summary><c>battery</c> feature.</summary>
    Battery,
    /// <summary><c>camera</c> feature.</summary>
    Camera,
    /// <summary><c>cross-origin-isolated</c> feature.</summary>
    CrossOriginIsolated,
    /// <summary><c>display-capture</c> feature.</summary>
    DisplayCapture,
    /// <summary><c>document-domain</c> feature.</summary>
    DocumentDomain,
    /// <summary><c>encrypted-media</c> feature.</summary>
    EncryptedMedia,
    /// <summary><c>execution-while-not-rendered</c> feature.</summary>
    ExecutionWhileNotRendered,
    /// <summary><c>execution-while-out-of-viewport</c> feature.</summary>
    ExecutionWhileOutOfViewport,
    /// <summary><c>fullscreen</c> feature.</summary>
    Fullscreen,
    /// <summary><c>geolocation</c> feature.</summary>
    Geolocation,
    /// <summary><c>gyroscope</c> feature.</summary>
    Gyroscope,
    /// <summary><c>hid</c> feature.</summary>
    Hid,
    /// <summary><c>idle-detection</c> feature.</summary>
    IdleDetection,
    /// <summary><c>magnetometer</c> feature.</summary>
    Magnetometer,
    /// <summary><c>microphone</c> feature.</summary>
    Microphone,
    /// <summary><c>midi</c> feature.</summary>
    Midi,
    /// <summary><c>navigation-override</c> feature.</summary>
    NavigationOverride,
    /// <summary><c>payment</c> feature.</summary>
    Payment,
    /// <summary><c>picture-in-picture</c> feature.</summary>
    PictureInPicture,
    /// <summary><c>publickey-credentials-get</c> feature.</summary>
    PublickeyCredentialsGet,
    /// <summary><c>screen-wake-lock</c> feature.</summary>
    ScreenWakeLock,
    /// <summary><c>serial</c> feature.</summary>
    Serial,
    /// <summary><c>sync-xhr</c> feature.</summary>
    SyncXhr,
    /// <summary><c>usb</c> feature.</summary>
    Usb,
    /// <summary><c>web-share</c> feature.</summary>
    WebShare,
    /// <summary><c>xr-spatial-tracking</c> feature.</summary>
    XrSpatialTracking,
    /// <summary><c>bluetooth</c> feature (Web Bluetooth).</summary>
    Bluetooth,
    /// <summary><c>browsing-topics</c> feature (Topics API).</summary>
    BrowsingTopics,
    /// <summary><c>clipboard-read</c> feature.</summary>
    ClipboardRead,
    /// <summary><c>clipboard-write</c> feature.</summary>
    ClipboardWrite,
    /// <summary><c>compute-pressure</c> feature.</summary>
    ComputePressure,
    /// <summary><c>gamepad</c> feature.</summary>
    Gamepad,
    /// <summary><c>identity-credentials-get</c> feature (FedCM).</summary>
    IdentityCredentialsGet,
    /// <summary><c>keyboard-map</c> feature (Keyboard Map API).</summary>
    KeyboardMap,
    /// <summary><c>local-fonts</c> feature (Local Font Access API).</summary>
    LocalFonts,
    /// <summary><c>otp-credentials</c> feature (WebOTP).</summary>
    OtpCredentials,
    /// <summary><c>speaker-selection</c> feature.</summary>
    SpeakerSelection,
    /// <summary><c>storage-access</c> feature (Storage Access API).</summary>
    StorageAccess,
    /// <summary><c>window-management</c> feature (Window Management API).</summary>
    WindowManagement,
    /// <summary><c>attribution-reporting</c> feature (Attribution Reporting API).</summary>
    AttributionReporting,
    /// <summary><c>private-state-token-issuance</c> feature (Private State Tokens).</summary>
    PrivateStateTokenIssuance,
    /// <summary><c>private-state-token-redemption</c> feature (Private State Tokens).</summary>
    PrivateStateTokenRedemption
}
