using Microsoft.Extensions.Logging.Abstractions;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Infrastructure;
using SafeWebCore.FraudDetection.Models;
using SafeWebCore.FraudDetection.Options;

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>Options resolver that returns a fixed configuration and records the tenant it was asked for.</summary>
internal sealed class StubOptionsResolver(FraudDetectionOptions options) : IFraudDetectionOptionsResolver
{
    public string? LastTenantId { get; private set; }

    public FraudDetectionOptions GetCurrent(string? tenantId)
    {
        LastTenantId = tenantId;
        return options;
    }
}

/// <summary>Dispatcher that records the last <see cref="FraudEvent"/> it received.</summary>
internal sealed class RecordingFraudEventDispatcher : IFraudEventDispatcher
{
    public FraudEvent? LastEvent { get; private set; }

    public void Dispatch(FraudEvent fraudEvent) => LastEvent = fraudEvent;
}

/// <summary>Geo-IP service stub that returns fixed values and counts how often it is consulted.</summary>
internal sealed class StubGeoIpService(string? countryCode, string? timezone) : IGeoIpService
{
    public int CountryLookups { get; private set; }

    public int TimezoneLookups { get; private set; }

    public string? GetCountryCode(string ipAddress)
    {
        CountryLookups++;
        return countryCode;
    }

    public string? GetTimezone(string ipAddress)
    {
        TimezoneLookups++;
        return timezone;
    }
}

/// <summary>Factory for <see cref="GeoCulturalConsistencyDetector"/> test instances.</summary>
internal static class GeoDetectorFactory
{
    internal static GeoCulturalConsistencyOptions Options() => new()
    {
        ExpectedCountries = ["NL"],
        InconsistentTimezones = ["Europe/Moscow"],
        InconsistentLanguageCodes = ["ru"],
    };

    internal static ClientFingerprintData Data(
        string? country = null,
        string? timezone = null,
        IReadOnlyList<string>? languages = null,
        string? acceptLanguage = null,
        bool cyrillic = false,
        string? ip = null,
        string? tenantId = null,
        IReadOnlyDictionary<string, string>? headers = null) => new()
        {
            ResolvedCountryCode = country,
            SystemTimezone = timezone,
            BrowserLanguages = languages ?? [],
            AcceptLanguage = acceptLanguage,
            HasCyrillicFontSupport = cyrillic,
            IpAddress = ip,
            TenantId = tenantId,
            RequestHeaders = headers ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
        };

    internal static GeoCulturalConsistencyDetector Create(
        bool enableGeo = true,
        bool enablePenTest = false,
        PenTestDetectionOptions? penTest = null,
        StubGeoIpService? geoIp = null,
        RecordingPenTestSender? sender = null,
        RecordingFraudEventDispatcher? dispatcher = null,
        TimeProvider? clock = null,
        GeoCulturalConsistencyOptions? geo = null,
        StubOptionsResolver? resolver = null) =>
        new(
            resolver ?? new StubOptionsResolver(new FraudDetectionOptions
            {
                EnableGeoCulturalConsistency = enableGeo,
                EnablePenTestDetection = enablePenTest,
                GeoCulturalConsistency = geo ?? Options(),
                PenTestDetection = penTest ?? new PenTestDetectionOptions(),
            }),
            NullLogger<GeoCulturalConsistencyDetector>.Instance,
            sender ?? new RecordingPenTestSender(),
            geoIp,
            clock,
            dispatcher);
}
