using Microsoft.AspNetCore.Authentication.JwtBearer;
using SafeWebCore.JwtBearer;

namespace SafeWebCore.JwtBearer.Tests;

/// <summary>
/// Branch tests for <see cref="JwtBearerConfigurationValidator"/>: the null guard and the
/// whitespace/empty-list edges of the audience and issuer checks.
/// </summary>
public sealed class JwtBearerConfigurationValidatorBranchTests
{
    [Fact]
    public void FindIssuesRejectsNullOptions()
    {
        Assert.Throws<ArgumentNullException>(() => JwtBearerConfigurationValidator.FindIssues(null!));
    }

    [Fact]
    public void FindIssuesAcceptsConfiguredAudiences()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ValidateAudience = true;
        options.TokenValidationParameters.ValidateIssuer = false;
        options.TokenValidationParameters.ValidAudiences = new[] { "api" };

        Assert.Empty(JwtBearerConfigurationValidator.FindIssues(options));
    }

    [Fact]
    public void FindIssuesReportsIssuerWhenMetadataAddressIsWhitespace()
    {
        var options = new JwtBearerOptions { MetadataAddress = "   " };
        options.TokenValidationParameters.ValidateAudience = false;
        options.TokenValidationParameters.ValidateIssuer = true;

        var issues = JwtBearerConfigurationValidator.FindIssues(options);

        var issue = Assert.Single(issues);
        Assert.Contains("Issuer validation is enabled", issue, StringComparison.Ordinal);
    }

    [Fact]
    public void FindIssuesReportsIssuerWhenValidIssuerIsWhitespace()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ValidateAudience = false;
        options.TokenValidationParameters.ValidateIssuer = true;
        options.TokenValidationParameters.ValidIssuer = "   ";

        var issues = JwtBearerConfigurationValidator.FindIssues(options);

        var issue = Assert.Single(issues);
        Assert.Contains("Issuer validation is enabled", issue, StringComparison.Ordinal);
    }

    [Fact]
    public void FindIssuesAcceptsConfiguredIssuersList()
    {
        var options = new JwtBearerOptions();
        options.TokenValidationParameters.ValidateAudience = false;
        options.TokenValidationParameters.ValidateIssuer = true;
        options.TokenValidationParameters.ValidIssuers = new[] { "https://issuer.example.com" };

        Assert.Empty(JwtBearerConfigurationValidator.FindIssues(options));
    }
}
