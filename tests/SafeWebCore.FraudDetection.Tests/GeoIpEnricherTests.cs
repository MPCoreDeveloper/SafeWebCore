using SafeWebCore.FraudDetection.Infrastructure;
using SafeWebCore.FraudDetection.Models;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Tests for the geo-IP enrichment helper the detectors delegate to.
/// </summary>
public sealed class GeoIpEnricherTests
{
    [Fact]
    public void ReturnsTheSameInstanceWhenServiceIsNull()
    {
        var data = new ClientFingerprintData { IpAddress = "1.2.3.4" };

        Assert.Same(data, GeoIpEnricher.Enrich(data, null));
    }

    [Fact]
    public void ReturnsTheSameInstanceWhenIpAddressIsMissing()
    {
        var data = new ClientFingerprintData { IpAddress = "   " };
        var service = new StubGeoIpService("RU", "Europe/Moscow");

        Assert.Same(data, GeoIpEnricher.Enrich(data, service));
        Assert.Equal(0, service.CountryLookups);
    }

    [Fact]
    public void FillsCountryAndTimezoneWhenBothAreMissing()
    {
        var data = new ClientFingerprintData { IpAddress = "1.2.3.4" };

        var enriched = GeoIpEnricher.Enrich(data, new StubGeoIpService("RU", "Europe/Moscow"));

        Assert.Equal("RU", enriched.ResolvedCountryCode);
        Assert.Equal("Europe/Moscow", enriched.SystemTimezone);
    }

    [Fact]
    public void KeepsPrePopulatedCountryAndOnlyLooksUpTimezone()
    {
        var data = new ClientFingerprintData { IpAddress = "1.2.3.4", ResolvedCountryCode = "NL" };
        var service = new StubGeoIpService("RU", "Europe/Moscow");

        var enriched = GeoIpEnricher.Enrich(data, service);

        Assert.Equal("NL", enriched.ResolvedCountryCode);
        Assert.Equal("Europe/Moscow", enriched.SystemTimezone);
        Assert.Equal(0, service.CountryLookups);
        Assert.Equal(1, service.TimezoneLookups);
    }

    [Fact]
    public void ReturnsTheSameInstanceWhenNothingChanges()
    {
        var data = new ClientFingerprintData
        {
            IpAddress = "1.2.3.4",
            ResolvedCountryCode = "NL",
            SystemTimezone = "Europe/Amsterdam",
        };
        var service = new StubGeoIpService("RU", "Europe/Moscow");

        Assert.Same(data, GeoIpEnricher.Enrich(data, service));
        Assert.Equal(0, service.CountryLookups);
        Assert.Equal(0, service.TimezoneLookups);
    }
}
