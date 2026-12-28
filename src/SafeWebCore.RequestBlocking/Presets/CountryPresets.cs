namespace SafeWebCore.RequestBlocking.Presets;

/// <summary>
/// Ready-made country lists for the most common European blocking scenarios.
/// </summary>
/// <remarks>
/// Use them with <c>RequestBlockingOptions.AllowOnlyCountries(...)</c> or pass a list to
/// <c>AllowedCountries</c>/<c>BlockedCountries</c> directly. Country codes are ISO 3166-1 alpha-2.
/// </remarks>
public static class CountryPresets
{
    /// <summary>The Netherlands only: <c>NL</c>.</summary>
    public static readonly string[] Netherlands = ["NL"];

    /// <summary>The Benelux: <c>NL</c>, <c>BE</c> and <c>LU</c>.</summary>
    public static readonly string[] Benelux = ["NL", "BE", "LU"];

    /// <summary>All 27 member states of the European Union.</summary>
    public static readonly string[] EuropeanUnion =
    [
        "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE",
        "IT", "LV", "LT", "LU", "MT", "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE"
    ];

    /// <summary>The European Economic Area: the EU plus Iceland, Liechtenstein and Norway.</summary>
    public static readonly string[] EuropeanEconomicArea =
    [
        "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE",
        "IT", "LV", "LT", "LU", "MT", "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE",
        "IS", "LI", "NO"
    ];
}
