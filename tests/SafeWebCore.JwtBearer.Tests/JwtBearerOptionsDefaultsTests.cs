using SafeWebCore.JwtBearer;

namespace SafeWebCore.JwtBearer.Tests;

/// <summary>
/// Pins every default of <see cref="JwtBearerHardeningOptions"/> and <see cref="JwtAuthorityValidationOptions"/>,
/// so a weakened default fails a test instead of silently reducing the out-of-the-box posture.
/// </summary>
public sealed class JwtBearerOptionsDefaultsTests
{
    [Fact]
    public void HardeningOptionsDefaultsAreStrict()
    {
        var options = new JwtBearerHardeningOptions();

        Assert.True(options.RequireSignedTokens);
        Assert.True(options.RequireExpirationTime);
        Assert.True(options.ValidateLifetime);
        Assert.True(options.RequireTokenType);
        Assert.Equal(2, options.AllowedTokenTypes.Count);
        Assert.Equal("JWT", options.AllowedTokenTypes[0]);
        Assert.Equal("at+jwt", options.AllowedTokenTypes[1]);
        Assert.False(options.RequireJwtId);
        Assert.False(options.RequireNotBefore);
        Assert.False(options.RequireIssuedAt);
        Assert.Equal(TimeSpan.FromMinutes(5), options.MaximumClockSkew);
        Assert.Null(options.MaximumTokenLifetime);
        Assert.Empty(options.AllowedAlgorithms);
        Assert.False(options.ValidateIssuer);
        Assert.Empty(options.ValidIssuers);
        Assert.False(options.ValidateAudience);
        Assert.Empty(options.ValidAudiences);
        Assert.True(options.EnableRuntimeMetadataLogging);
    }

    [Fact]
    public void AuthorityValidationOptionsDefaultsAreSecureAndOptIn()
    {
        var options = new JwtAuthorityValidationOptions();

        Assert.Null(options.Scheme);
        Assert.False(options.FailFast);
        Assert.True(options.EnforceStaticConfigurationChecks);
        Assert.True(options.RequireSigningKeys);
        Assert.Null(options.PeriodicValidationInterval);
    }
}
