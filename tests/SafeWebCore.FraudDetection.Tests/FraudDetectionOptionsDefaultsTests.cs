using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

// This file asserts the documented defaults of the fraud-detection options, including the legacy
// WesternDetectorOptions, so a changed default fails a test instead of drifting silently.
#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Pins the documented default values of the fraud-detection option types.
/// </summary>
public sealed class FraudDetectionOptionsDefaultsTests
{
    [Fact]
    public void FraudDetectionOptionsDefaultsAreDocumented()
    {
        var options = new FraudDetectionOptions();

        Assert.Equal("SafeWebCore:FraudDetection", FraudDetectionOptions.DefaultSectionName);
        Assert.True(options.EnableWesternImpersonation);
        Assert.False(options.EnableGeoCulturalConsistency);
        Assert.True(options.EnablePenTestDetection);
        Assert.NotNull(options.WesternImpersonation);
        Assert.NotNull(options.GeoCulturalConsistency);
        Assert.NotNull(options.PenTestDetection);
    }

    [Fact]
    public void GeoCulturalConsistencyOptionsDefaultsAreDocumented()
    {
        var options = new GeoCulturalConsistencyOptions();

        Assert.Empty(options.ExpectedCountries);
        Assert.Empty(options.KnownTravelCountries);
        Assert.Empty(options.InconsistentTimezones);
        Assert.Empty(options.TravelTimezones);
        Assert.Empty(options.InconsistentLanguageCodes);
        Assert.Equal(30, options.MediumSuspicionThreshold);
        Assert.Equal(65, options.HighSuspicionThreshold);
        Assert.Equal(85, options.HighInconsistencyThreshold);
        Assert.True(options.EnableTravelMode);
        Assert.True(options.EnableDeviceFingerprinting);
    }

    [Fact]
    public void WesternDetectorOptionsScalarDefaultsAreDocumented()
    {
        var options = new WesternDetectorOptions();

        Assert.Equal(30, options.MediumSuspicionThreshold);
        Assert.Equal(65, options.HighSuspicionThreshold);
        Assert.Equal(85, options.FakeWesternThreshold);
        Assert.True(options.EnableTravelMode);
        Assert.True(options.EnableDeviceFingerprinting);
    }

    [Fact]
    public void WesternDetectorOptionsAllowedCountriesDefaultsAreExact()
    {
        string[] expected =
        [
            "NL", "BE", "DE", "FR", "GB", "US", "CA", "AU", "NZ",
            "IE", "AT", "CH", "LU", "DK", "SE", "NO", "FI",
            "IT", "ES", "PT"
        ];

        Assert.True(
            new WesternDetectorOptions().AllowedCountries.SetEquals(expected),
            "AllowedCountries defaults drifted from the documented set.");
    }

    [Fact]
    public void WesternDetectorOptionsKnownVacationCountriesDefaultsAreExact()
    {
        string[] expected =
        [
            "TR", "MA", "TN", "EG", "TH", "ID", "PH", "VN",
            "MX", "CU", "DO", "BR", "AE", "QA", "BH",
            "JP", "SG", "GR", "HR", "MT", "CY", "ZA", "KE", "MU"
        ];

        Assert.True(
            new WesternDetectorOptions().KnownVacationCountries.SetEquals(expected),
            "KnownVacationCountries defaults drifted from the documented set.");
    }

    [Fact]
    public void WesternDetectorOptionsSuspiciousTimezonesDefaultsAreExact()
    {
        string[] expected =
        [
            "Europe/Moscow", "Europe/Kaliningrad", "Europe/Samara",
            "Asia/Yekaterinburg", "Asia/Omsk", "Asia/Krasnoyarsk",
            "Asia/Irkutsk", "Asia/Yakutsk", "Asia/Vladivostok",
            "Asia/Magadan", "Asia/Sakhalin", "Asia/Kamchatka",
            "Asia/Shanghai", "Asia/Chongqing", "Asia/Urumqi", "Asia/Taipei",
            "Asia/Seoul", "Asia/Pyongyang",
            "Asia/Kolkata", "Asia/Karachi", "Asia/Dhaka",
            "Asia/Riyadh", "Asia/Baghdad", "Asia/Aden", "Asia/Muscat",
            "Asia/Tashkent", "Asia/Samarkand", "Asia/Bishkek", "Asia/Almaty",
            "Asia/Ashgabat", "Asia/Dushanbe",
            "Asia/Tehran",
            "Europe/Minsk"
        ];

        Assert.True(
            new WesternDetectorOptions().SuspiciousTimezones.SetEquals(expected),
            "SuspiciousTimezones defaults drifted from the documented set.");
    }

    [Fact]
    public void WesternDetectorOptionsVacationTimezonesDefaultsAreExact()
    {
        string[] expected =
        [
            "Europe/Istanbul", "Africa/Casablanca", "Africa/Tunis",
            "Africa/Cairo", "Asia/Bangkok", "Asia/Jakarta",
            "Asia/Manila", "Asia/Ho_Chi_Minh", "America/Mexico_City",
            "America/Havana", "Asia/Dubai", "Asia/Tokyo",
            "Asia/Singapore", "Africa/Johannesburg", "Africa/Nairobi",
            "Indian/Mauritius", "Asia/Nicosia", "Europe/Athens",
            "Europe/Zagreb", "Europe/Valletta"
        ];

        Assert.True(
            new WesternDetectorOptions().VacationTimezones.SetEquals(expected),
            "VacationTimezones defaults drifted from the documented set.");
    }

    [Fact]
    public void WesternDetectorOptionsNonWesternLanguageCodesDefaultsAreExact()
    {
        string[] expected =
        [
            "ru", "uk", "be", "bg", "mk", "sr", "bs",
            "zh", "ja", "ko",
            "ar", "fa", "ur", "ps",
            "hi", "mr", "ne", "bn", "gu", "pa", "ta", "te", "kn", "ml",
            "kk", "ky", "uz", "tk", "mn", "tg",
            "he", "yi",
            "am", "ti", "so"
        ];

        Assert.True(
            new WesternDetectorOptions().NonWesternLanguageCodes.SetEquals(expected),
            "NonWesternLanguageCodes defaults drifted from the documented set.");
    }

    [Fact]
    public void PenTestDetectionOptionsDefaultsAreDocumented()
    {
        var options = new PenTestDetectionOptions();

        Assert.Equal("X-PenTest-Authorized", options.AuthorizationHeaderName);
        Assert.Null(options.AuthorizationHeaderSecret);

        Assert.Equal(4, options.ScannerHeaders.Count);
        Assert.Contains("X-ZAP-Initiator", options.ScannerHeaders);
        Assert.Equal(8, options.ScannerUserAgentTokens.Count);
        Assert.Contains("owasp zap", options.ScannerUserAgentTokens);
        Assert.Equal(6, options.ScannerPathFragments.Count);
        Assert.Contains("/.env", options.ScannerPathFragments);

        Assert.Equal(TimeSpan.FromSeconds(15), options.BurstWindow);
        Assert.Equal(30, options.BurstRequestThreshold);
        Assert.Equal(60, options.ScannerScoreThreshold);
        Assert.Equal(RecommendedAction.BlockRequest, options.ScannerRecommendedAction);
        Assert.True(options.SendAuthorizationCheckEmail);
        Assert.Equal(TimeSpan.FromMinutes(10), options.NotificationCooldown);
        Assert.Equal("Is this an authorized penetration test?", options.AuthorizationCheckSubject);
    }

    [Fact]
    public void PenTestDetectionScannerHeadersDefaultsAreExact()
    {
        string[] expected = ["X-ZAP-Initiator", "X-ZAP-Scan-ID", "X-Burp", "X-Nessus-Scan"];

        Assert.True(
            new PenTestDetectionOptions().ScannerHeaders.SetEquals(expected),
            "ScannerHeaders defaults drifted from the documented set.");
    }

    [Fact]
    public void PenTestDetectionScannerUserAgentTokensDefaultsAreExact()
    {
        string[] expected =
        [
            "owasp zap", "burp", "tenable", "nessus", "nikto", "sqlmap", "acunetix", "nmap"
        ];

        Assert.True(
            new PenTestDetectionOptions().ScannerUserAgentTokens.SetEquals(expected),
            "ScannerUserAgentTokens defaults drifted from the documented set.");
    }

    [Fact]
    public void PenTestDetectionScannerPathFragmentsDefaultsAreExact()
    {
        string[] expected =
        [
            "/.env", "/wp-admin", "/phpmyadmin", "/actuator", "/.git", "/vendor/phpunit"
        ];

        Assert.True(
            new PenTestDetectionOptions().ScannerPathFragments.SetEquals(expected),
            "ScannerPathFragments defaults drifted from the documented set.");
    }
}
