using System.Net;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using SafeWebCore.JwtBearer;
using ExtOptions = Microsoft.Extensions.Options.Options;

namespace SafeWebCore.JwtBearer.Tests;

/// <summary>
/// Tests for <see cref="JwtBearerLoggingConfigurationPostConfigure"/>: the opt-out switch, the wrapping of a
/// plain manager and the guard against double-wrapping.
/// </summary>
public sealed class JwtBearerLoggingConfigurationPostConfigureTests
{
    [Fact]
    public void SkipsWrappingWhenRuntimeMetadataLoggingIsDisabled()
    {
        var inner = new FakeBaseManager();
        var options = new JwtBearerOptions { ConfigurationManager = inner };
        var postConfigure = Create(new JwtBearerHardeningOptions { EnableRuntimeMetadataLogging = false });

        postConfigure.PostConfigure(JwtBearerDefaults.AuthenticationScheme, options);

        Assert.Same(inner, options.ConfigurationManager);
    }

    [Fact]
    public void WrapsAPlainBaseConfigurationManager()
    {
        var inner = new FakeBaseManager();
        var options = new JwtBearerOptions { ConfigurationManager = inner };
        var postConfigure = Create(new JwtBearerHardeningOptions { EnableRuntimeMetadataLogging = true });

        postConfigure.PostConfigure(JwtBearerDefaults.AuthenticationScheme, options);

        var wrapped = Assert.IsType<LoggingConfigurationManager>(options.ConfigurationManager);
        Assert.Equal(inner.MetadataAddress, wrapped.MetadataAddress);
    }

    [Fact]
    public void DoesNotWrapAnAlreadyWrappedManager()
    {
        var inner = new FakeBaseManager();
        var alreadyWrapped = new LoggingConfigurationManager(inner, NullLogger.Instance);
        var options = new JwtBearerOptions { ConfigurationManager = alreadyWrapped };
        var postConfigure = Create(new JwtBearerHardeningOptions { EnableRuntimeMetadataLogging = true });

        postConfigure.PostConfigure(JwtBearerDefaults.AuthenticationScheme, options);

        Assert.Same(alreadyWrapped, options.ConfigurationManager);
    }

    [Fact]
    public void LeavesNonBaseConfigurationManagerUntouched()
    {
        var custom = new PlainConfigurationManager();
        var options = new JwtBearerOptions { ConfigurationManager = custom };
        var postConfigure = Create(new JwtBearerHardeningOptions { EnableRuntimeMetadataLogging = true });

        postConfigure.PostConfigure(JwtBearerDefaults.AuthenticationScheme, options);

        Assert.Same(custom, options.ConfigurationManager);
    }

    private static JwtBearerLoggingConfigurationPostConfigure Create(JwtBearerHardeningOptions hardening)
        => new(ExtOptions.Create(hardening), NullLogger<JwtBearerLoggingConfigurationPostConfigure>.Instance);

    private sealed class FakeBaseManager : BaseConfigurationManager, IConfigurationManager<OpenIdConnectConfiguration>
    {
        public FakeBaseManager() => MetadataAddress = "https://login.example.com/tenant/v2.0";

        public override Task<BaseConfiguration> GetBaseConfigurationAsync(CancellationToken cancel)
            => Task.FromException<BaseConfiguration>(
                new InvalidOperationException("IDX20803", new IOException("network") { Data = { [HttpDocumentRetriever.StatusCode] = HttpStatusCode.BadRequest } }));

        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel)
            => Task.FromResult(new OpenIdConnectConfiguration());

        public override void RequestRefresh()
        {
        }
    }

    private sealed class PlainConfigurationManager : IConfigurationManager<OpenIdConnectConfiguration>
    {
        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel)
            => Task.FromResult(new OpenIdConnectConfiguration());

        public void RequestRefresh()
        {
        }
    }
}
