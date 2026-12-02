using System.Net;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using SafeWebCore.JwtBearer;
using ExtOptions = Microsoft.Extensions.Options.Options;

namespace SafeWebCore.JwtBearer.Tests;

/// <summary>
/// Branch tests for <see cref="JwtAuthorityValidationGuard"/>: the constructor guards, scheme selection,
/// stop/dispose without a periodic loop, transient vs permanent reporting, the missing-signing-keys paths
/// and the authority-address fallbacks.
/// </summary>
public sealed class JwtAuthorityValidationGuardBranchTests
{
    [Fact]
    public void ConstructorRejectsNullJwtOptions()
    {
        Assert.Throws<ArgumentNullException>(() => new JwtAuthorityValidationGuard(
            null!,
            ExtOptions.Create(new JwtAuthorityValidationOptions()),
            NullLogger<JwtAuthorityValidationGuard>.Instance));
    }

    [Fact]
    public void ConstructorRejectsNullOptions()
    {
        Assert.Throws<ArgumentNullException>(() => new JwtAuthorityValidationGuard(
            new StubMonitor(new JwtBearerOptions()),
            null!,
            NullLogger<JwtAuthorityValidationGuard>.Instance));
    }

    [Fact]
    public void ConstructorRejectsNullLogger()
    {
        Assert.Throws<ArgumentNullException>(() => new JwtAuthorityValidationGuard(
            new StubMonitor(new JwtBearerOptions()),
            ExtOptions.Create(new JwtAuthorityValidationOptions()),
            null!));
    }

    [Fact]
    public void ConstructorThrowsWhenSchemeHasNoConfigurationManager()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => new JwtAuthorityValidationGuard(
            new StubMonitor(new JwtBearerOptions()),
            ExtOptions.Create(new JwtAuthorityValidationOptions()),
            NullLogger<JwtAuthorityValidationGuard>.Instance));

        Assert.Contains("no ConfigurationManager", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Bearer", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CustomSchemeIsHonoured()
    {
        var guard = CreateGuard(SuccessfulManager(), scheme: "Custom");

        var exception = await Record.ExceptionAsync(() => guard.StartAsync(TestContext.Current.CancellationToken));

        Assert.Null(exception);
    }

    [Fact]
    public async Task StopAsyncWithoutPeriodicLoopReturnsImmediately()
    {
        var guard = CreateGuard(SuccessfulManager());

        var exception = await Record.ExceptionAsync(() => guard.StopAsync(TestContext.Current.CancellationToken));

        Assert.Null(exception);
    }

    [Fact]
    public void DisposeWithoutPeriodicLoopIsSafe()
    {
        var guard = CreateGuard(SuccessfulManager());

        var exception = Record.Exception(() =>
        {
            guard.Dispose();
            guard.Dispose();
        });

        Assert.Null(exception);
    }

    [Fact]
    public async Task StartAsyncTransientFailureLogsWarningWithoutThrowing()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var manager = new FakeManager(() => Task.FromException<OpenIdConnectConfiguration>(new TimeoutException("timeout")));
        var guard = CreateGuard(manager, failFast: true, records: records);

        var exception = await Record.ExceptionAsync(() => guard.StartAsync(TestContext.Current.CancellationToken));

        Assert.Null(exception);
        Assert.Contains(records, record => record.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task StartAsyncEmptySigningKeysLogsOnlyTheError()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var guard = CreateGuard(EmptySigningKeysManager(), failFast: false, records: records);

        await guard.StartAsync(TestContext.Current.CancellationToken);

        Assert.Contains(records, record => record.Level == LogLevel.Error);
        Assert.DoesNotContain(records, record => record.Level == LogLevel.Information);
    }

    [Fact]
    public async Task StartAsyncEmptySigningKeysWarningPathDoesNotLogSuccess()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var guard = CreateGuard(EmptySigningKeysManager(), failFast: false, requireSigningKeys: false, records: records);

        await guard.StartAsync(TestContext.Current.CancellationToken);

        Assert.Contains(records, record => record.Level == LogLevel.Warning);
        Assert.DoesNotContain(records, record => record.Level == LogLevel.Information);
    }

    [Fact]
    public async Task StartAsyncSuccessLogsInformation()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var guard = CreateGuard(SuccessfulManager(), records: records);

        await guard.StartAsync(TestContext.Current.CancellationToken);

        Assert.Contains(records, record => record.Level == LogLevel.Information);
    }

    [Fact]
    public void IsPermanentReturnsFalseForHttp500()
    {
        var inner = new IOException("IDX20807");
        inner.Data[HttpDocumentRetriever.StatusCode] = HttpStatusCode.InternalServerError;

        Assert.False(JwtAuthorityValidationGuard.IsPermanent(new InvalidOperationException("outer", inner)));
    }

    [Fact]
    public async Task StartAsyncStaticChecksThrowOnInvalidConfiguration()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var guard = CreateGuard(
            SuccessfulManager(),
            failFast: true,
            enforceStaticConfigurationChecks: true,
            configureJwt: options => options.TokenValidationParameters.ValidateAudience = true,
            records: records);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => guard.StartAsync(TestContext.Current.CancellationToken));

        Assert.Contains("is invalid", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Audience", exception.Message, StringComparison.Ordinal);
        Assert.Contains(records, record => record.Level == LogLevel.Error);
    }

    [Fact]
    public async Task StartAsyncSkipsStaticChecksWhenDisabled()
    {
        var guard = CreateGuard(
            SuccessfulManager(),
            failFast: true,
            enforceStaticConfigurationChecks: false,
            configureJwt: options => options.TokenValidationParameters.ValidateAudience = true);

        var exception = await Record.ExceptionAsync(() => guard.StartAsync(TestContext.Current.CancellationToken));

        Assert.Null(exception);
    }

    [Fact]
    public async Task StartAsyncStaticChecksHonourCancelledToken()
    {
        var guard = CreateGuard(SuccessfulManager(), enforceStaticConfigurationChecks: true);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => guard.StartAsync(cts.Token));
    }

    [Fact]
    public async Task AuthorityAddressPrefersConfiguredAuthority()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var guard = CreateGuard(
            PermanentManager(),
            authority: "https://authority.example",
            metadataAddress: "https://metadata.example",
            records: records);

        await guard.StartAsync(TestContext.Current.CancellationToken);

        Assert.Contains(records, record => record.Message.Contains("https://authority.example", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AuthorityAddressUsesMetadataWhenAuthorityIsMissing()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var guard = CreateGuard(PermanentManager(), metadataAddress: "https://metadata.example", records: records);

        await guard.StartAsync(TestContext.Current.CancellationToken);

        Assert.Contains(records, record => record.Message.Contains("https://metadata.example", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AuthorityAddressFallsBackToMarkerWhenNothingIsConfigured()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var guard = CreateGuard(PermanentManager(), records: records);

        await guard.StartAsync(TestContext.Current.CancellationToken);

        Assert.Contains(records, record => record.Message.Contains("(no authority configured)", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PeriodicValidationNeverUsesTheFailFastPath()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var guard = CreateGuard(
            PermanentManager(),
            failFast: false,
            periodicInterval: TimeSpan.FromMilliseconds(80),
            records: records);

        await guard.StartAsync(TestContext.Current.CancellationToken);
        await Task.Delay(TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken);
        await guard.StopAsync(TestContext.Current.CancellationToken);

        Assert.Contains(records, record => record.Level == LogLevel.Error);
        Assert.DoesNotContain(records, record => record.Message.Contains("Periodic JWT authority validation failed", StringComparison.Ordinal));
    }

    private static JwtAuthorityValidationGuard CreateGuard(
        IConfigurationManager<OpenIdConnectConfiguration> manager,
        bool failFast = false,
        string? scheme = null,
        bool requireSigningKeys = true,
        bool enforceStaticConfigurationChecks = false,
        string? authority = null,
        string? metadataAddress = null,
        TimeSpan? periodicInterval = null,
        Action<JwtBearerOptions>? configureJwt = null,
        List<(LogLevel Level, string Message)>? records = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        if (records is not null)
        {
            services.AddSingleton<ILogger<JwtAuthorityValidationGuard>>(
                new RecordingLogger<JwtAuthorityValidationGuard>(records));
        }

        var targetScheme = scheme ?? JwtBearerDefaults.AuthenticationScheme;
        services.Configure<JwtBearerOptions>(targetScheme, options =>
        {
            options.ConfigurationManager = manager;
            options.Authority = authority!;
            options.MetadataAddress = metadataAddress!;
            options.TokenValidationParameters.ValidateAudience = false;
            options.TokenValidationParameters.ValidateIssuer = false;
            configureJwt?.Invoke(options);
        });

        services.Configure<JwtAuthorityValidationOptions>(options =>
        {
            options.Scheme = scheme;
            options.FailFast = failFast;
            options.EnforceStaticConfigurationChecks = enforceStaticConfigurationChecks;
            options.RequireSigningKeys = requireSigningKeys;
            options.PeriodicValidationInterval = periodicInterval;
        });

        services.AddHostedService<JwtAuthorityValidationGuard>();

        using var provider = services.BuildServiceProvider();
        return provider.GetServices<IHostedService>().OfType<JwtAuthorityValidationGuard>().Single();
    }

    private static FakeManager SuccessfulManager()
        => new(static () => Task.FromResult(ConfigurationWithPublicKeys()));

    private static FakeManager EmptySigningKeysManager()
        => new(() => Task.FromResult(new OpenIdConnectConfiguration()));

    private static FakeManager PermanentManager()
    {
        var inner = new IOException("IDX20807");
        inner.Data[HttpDocumentRetriever.StatusCode] = HttpStatusCode.BadRequest;
        var outer = new InvalidOperationException("IDX20803", inner);
        return new FakeManager(() => Task.FromException<OpenIdConnectConfiguration>(outer));
    }

    private static OpenIdConnectConfiguration ConfigurationWithPublicKeys()
        => new()
        {
            SigningKeys =
            {
                new JsonWebKey
                {
                    Kty = "RSA",
                    Use = "sig",
                    Kid = "test-key",
                    E = "AQAB",
                    N = "0vx7agoebGcQSuuPiLJXZptN9nndrQmbXEps2aiAFbWhM78LhWx4cbbfAAtVT86zwu1RK7aPFFxuhDR1L6tSoc_BJECPebWKRXjBZCiFV4n3oknjhMstn64tZ_2W-5JsGY4Hc5n9yBXArwl93lqt7_RN5w6Cf0h4QyQ5v-65YGjQR0_FDW2QvzqY368QQMicAtaSqzs8KJZgnYb9c7d0zgdAZHzu6qMQvRL5hajrn1n91CbOpbISD08qNLyrdkt-bFTWhAI4vMQFh6WeZu0fM4lFd2NcRwr3XPksINHaQ-G_xBniIqbw0Ls1jF44-csFCur-kEgU8awapJzKnqDKgw",
                },
            },
        };

    private sealed class StubMonitor(JwtBearerOptions value) : IOptionsMonitor<JwtBearerOptions>
    {
        public JwtBearerOptions CurrentValue => value;

        public JwtBearerOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<JwtBearerOptions, string?> listener) => null;
    }

    private sealed class FakeManager(Func<Task<OpenIdConnectConfiguration>> get) : IConfigurationManager<OpenIdConnectConfiguration>
    {
        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel) => get();

        public void RequestRefresh()
        {
        }
    }

    private sealed class RecordingLogger<T>(List<(LogLevel Level, string Message)> records) : ILogger<T>
        where T : class
    {
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => records.Add((logLevel, formatter(state, exception)));

        public bool IsEnabled(LogLevel logLevel) => true;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    }
}
