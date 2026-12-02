using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace SafeWebCore.JwtBearer.Tests;

/// <summary>
/// Direct tests for <see cref="JwtBearerHardeningApplication"/>: the parameter guards, the strictness-only
/// default rules, the clock-skew clamp, the algorithm/issuer/audience wiring and every claim constraint.
/// </summary>
public sealed class JwtBearerHardeningApplicationTests
{
    [Fact]
    public void ApplyRejectsNullOptions()
    {
        Assert.Throws<ArgumentNullException>(() =>
            JwtBearerHardeningApplication.Apply(null!, new JwtBearerHardeningOptions()));
    }

    [Fact]
    public void ApplyRejectsNullHardening()
    {
        Assert.Throws<ArgumentNullException>(() =>
            JwtBearerHardeningApplication.Apply(new JwtBearerOptions(), null!));
    }

    [Fact]
    public void ApplyTightensDefaultValidationFlagsFromFalseToTrue()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.RequireSignedTokens = false;
        options.TokenValidationParameters.RequireExpirationTime = false;
        options.TokenValidationParameters.ValidateLifetime = false;

        JwtBearerHardeningApplication.Apply(options, new JwtBearerHardeningOptions());

        Assert.True(options.TokenValidationParameters.RequireSignedTokens);
        Assert.True(options.TokenValidationParameters.RequireExpirationTime);
        Assert.True(options.TokenValidationParameters.ValidateLifetime);
    }

    [Fact]
    public void ApplyUsesMaximumClockSkewWhenNoTighterValueExists()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ClockSkew = TimeSpan.Zero;
        var hardening = new JwtBearerHardeningOptions { MaximumClockSkew = TimeSpan.FromMinutes(5) };

        JwtBearerHardeningApplication.Apply(options, hardening);

        Assert.Equal(TimeSpan.FromMinutes(5), options.TokenValidationParameters.ClockSkew);
    }

    [Fact]
    public void ApplyLeavesClockSkewWhenMaximumIsNotPositive()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ClockSkew = TimeSpan.FromMinutes(1);
        var hardening = new JwtBearerHardeningOptions { MaximumClockSkew = TimeSpan.Zero };

        JwtBearerHardeningApplication.Apply(options, hardening);

        Assert.Equal(TimeSpan.FromMinutes(1), options.TokenValidationParameters.ClockSkew);
    }

    [Fact]
    public void ApplyLeavesValidAlgorithmsNullWhenNoRestrictionIsConfigured()
    {
        var options = new JwtBearerOptions();

        JwtBearerHardeningApplication.Apply(options, new JwtBearerHardeningOptions());

        Assert.Null(options.TokenValidationParameters.ValidAlgorithms);
    }

    [Fact]
    public void ApplyThrowsWhenAllowedAlgorithmsContainsNoneAmongOthers()
    {
        var options = new JwtBearerOptions();
        var hardening = new JwtBearerHardeningOptions();
        hardening.AllowedAlgorithms.Add("RS256");
        hardening.AllowedAlgorithms.Add("none");

        var exception = Assert.Throws<InvalidOperationException>(
            () => JwtBearerHardeningApplication.Apply(options, hardening));

        Assert.Contains("must not be allowed", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ApplyMergesIssuersWhenValidationIsEnabled()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ValidateIssuer = false;
        var hardening = new JwtBearerHardeningOptions { ValidateIssuer = true };
        hardening.ValidIssuers.Add("https://issuer.example.com");

        JwtBearerHardeningApplication.Apply(options, hardening);

        Assert.True(options.TokenValidationParameters.ValidateIssuer);
        Assert.Contains("https://issuer.example.com", options.TokenValidationParameters.ValidIssuers);
    }

    [Fact]
    public void ApplyLeavesIssuerValidationOffWhenNotEnabled()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ValidateIssuer = false;

        JwtBearerHardeningApplication.Apply(options, new JwtBearerHardeningOptions { ValidateIssuer = false });

        Assert.False(options.TokenValidationParameters.ValidateIssuer);
    }

    [Fact]
    public void ApplyMergesAudiencesWhenNoExistingListIsPresent()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ValidAudiences = null;
        var hardening = new JwtBearerHardeningOptions { ValidateAudience = true };
        hardening.ValidAudiences.Add("api");

        JwtBearerHardeningApplication.Apply(options, hardening);

        Assert.NotNull(options.TokenValidationParameters.ValidAudiences);
        Assert.Equal("api", Assert.Single(options.TokenValidationParameters.ValidAudiences));
    }

    [Fact]
    public void ApplyLeavesAudienceListUntouchedWhenNothingIsConfigured()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ValidAudiences = null;

        JwtBearerHardeningApplication.Apply(options, new JwtBearerHardeningOptions { ValidateAudience = true });

        Assert.Null(options.TokenValidationParameters.ValidAudiences);
    }

    [Fact]
    public void ApplyLeavesIssuerListUntouchedWhenNothingIsConfigured()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ValidIssuers = null;

        JwtBearerHardeningApplication.Apply(options, new JwtBearerHardeningOptions { ValidateIssuer = true });

        Assert.Null(options.TokenValidationParameters.ValidIssuers);
    }

    [Fact]
    public async Task OnTokenValidatedRunsHardeningAfterSuccessfulExistingHandler()
    {
        var context = CreateContext(BuildToken(typ: "pop"));

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(
            context, static _ => Task.CompletedTask, new JwtBearerHardeningOptions());

        Assert.False(context.Result?.Succeeded);
        var message = context.Result?.Failure?.Message;
        Assert.NotNull(message);
        Assert.Contains("typ header", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnTokenValidatedKeepsExistingFailureAndSkipsHardening()
    {
        var context = CreateContext(BuildToken(typ: "pop"));

        static Task Existing(TokenValidatedContext ctx)
        {
            ctx.Fail("existing failure");
            return Task.CompletedTask;
        }

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, Existing, new JwtBearerHardeningOptions());

        Assert.StartsWith("existing failure", context.Result?.Failure?.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnTokenValidatedIgnoresMissingSecurityToken()
    {
        var context = CreateContext(token: null);
        var hardening = new JwtBearerHardeningOptions { RequireJwtId = true };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.Null(context.Result);
    }

    [Fact]
    public async Task OnTokenValidatedRejectsMissingIssuedAt()
    {
        var context = CreateContext(BuildToken(typ: "JWT", issuedAt: null));
        var hardening = new JwtBearerHardeningOptions { RequireIssuedAt = true, RequireTokenType = false };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.False(context.Result?.Succeeded);
        var message = context.Result?.Failure?.Message;
        Assert.NotNull(message);
        Assert.Contains("iat", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnTokenValidatedAcceptsPresentIssuedAt()
    {
        var context = CreateContext(BuildToken(typ: "JWT", issuedAt: 1_700_000_000));
        var hardening = new JwtBearerHardeningOptions { RequireIssuedAt = true, RequireTokenType = false };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.Null(context.Result);
    }

    [Fact]
    public async Task OnTokenValidatedRejectsMissingNotBefore()
    {
        var context = CreateContext(BuildToken(typ: "JWT", notBefore: null));
        var hardening = new JwtBearerHardeningOptions { RequireNotBefore = true, RequireTokenType = false };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.False(context.Result?.Succeeded);
        var message = context.Result?.Failure?.Message;
        Assert.NotNull(message);
        Assert.Contains("nbf", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnTokenValidatedIgnoresJwtIdWhenNotRequired()
    {
        var context = CreateContext(BuildToken(typ: "JWT", jti: null));
        var hardening = new JwtBearerHardeningOptions { RequireJwtId = false, RequireTokenType = false };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.Null(context.Result);
    }

    [Fact]
    public async Task OnTokenValidatedRejectsMissingJwtIdOnJwtSecurityToken()
    {
        var context = CreateContext(new JwtSecurityToken(new JwtHeader(), new JwtPayload()));
        var hardening = new JwtBearerHardeningOptions { RequireJwtId = true, RequireTokenType = false };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.False(context.Result?.Succeeded);
        var message = context.Result?.Failure?.Message;
        Assert.NotNull(message);
        Assert.Contains("jti", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnTokenValidatedAcceptsLifetimeEqualToMaximum()
    {
        var context = CreateContext(BuildToken(typ: "JWT", notBefore: 1_000, expiresAt: 4_600, issuedAt: 900));
        var hardening = new JwtBearerHardeningOptions { MaximumTokenLifetime = TimeSpan.FromHours(1), RequireTokenType = false };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.Null(context.Result);
    }

    [Fact]
    public async Task OnTokenValidatedIgnoresZeroMaximumLifetime()
    {
        var context = CreateContext(BuildToken(typ: "JWT", notBefore: 1_000, expiresAt: 4_600, issuedAt: 900));
        var hardening = new JwtBearerHardeningOptions { MaximumTokenLifetime = TimeSpan.Zero, RequireTokenType = false };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.Null(context.Result);
    }

    [Fact]
    public async Task OnTokenValidatedRejectsExcessiveLifetimeWithMessage()
    {
        var context = CreateContext(BuildToken(typ: "JWT", notBefore: 1_000, expiresAt: 10_600, issuedAt: 900));
        var hardening = new JwtBearerHardeningOptions { MaximumTokenLifetime = TimeSpan.FromMinutes(1), RequireTokenType = false };

        await JwtBearerHardeningApplication.OnTokenValidatedAsync(context, existing: null, hardening);

        Assert.False(context.Result?.Succeeded);
        var message = context.Result?.Failure?.Message;
        Assert.NotNull(message);
        Assert.Contains("exceeds the maximum", message, StringComparison.Ordinal);
    }

    private static TokenValidatedContext CreateContext(SecurityToken? token)
    {
        var scheme = new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler));
        return new TokenValidatedContext(new DefaultHttpContext(), scheme, new JwtBearerOptions())
        {
            SecurityToken = token!,
        };
    }

    private static JsonWebToken BuildToken(
        string typ = "JWT",
        string? jti = "jti-1",
        long? notBefore = 1_700_000_000,
        long? expiresAt = 1_700_003_600,
        long? issuedAt = 1_699_999_000)
    {
        var parts = new List<string>();
        if (jti is not null)
        {
            parts.Add($"\"jti\":\"{jti}\"");
        }

        if (notBefore is not null)
        {
            parts.Add($"\"nbf\":{notBefore}");
        }

        if (expiresAt is not null)
        {
            parts.Add($"\"exp\":{expiresAt}");
        }

        if (issuedAt is not null)
        {
            parts.Add($"\"iat\":{issuedAt}");
        }

        var header = Encode($"{{\"alg\":\"none\",\"typ\":\"{typ}\"}}");
        var payload = Encode("{" + string.Join(",", parts) + "}");
        return new JsonWebToken($"{header}.{payload}.sig");
    }

    private static string Encode(string json)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
