using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using SafeWebCore.JwtBearer;

namespace SafeWebCore.JwtBearer.Tests;

/// <summary>
/// Edge tests for <see cref="LoggingConfigurationManager"/>: the constructor guards and the metadata-address
/// resolution used in the failure log line.
/// </summary>
public sealed class LoggingConfigurationManagerEdgeTests
{
    [Fact]
    public void ConstructorRejectsNullInner()
    {
        Assert.Throws<ArgumentNullException>(() => new LoggingConfigurationManager(null!, NullLogger.Instance));
    }

    [Fact]
    public void ConstructorRejectsNullLogger()
    {
        Assert.Throws<ArgumentNullException>(() => new LoggingConfigurationManager(new ThrowingManager(), null!));
    }

    [Fact]
    public async Task FailureLogUsesTheWrapperAddressWhenSet()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var inner = new ThrowingManager { MetadataAddress = "https://inner.example" };
        var manager = new LoggingConfigurationManager(inner, new RecordingLogger(records));
        manager.MetadataAddress = "https://mine.example";

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => manager.GetBaseConfigurationAsync(CancellationToken.None));

        var record = Assert.Single(records);
        Assert.Contains("https://mine.example", record.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailureLogFallsBackToUnknownWhenNoAddressIsAvailable()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var inner = new ThrowingManager { MetadataAddress = null! };
        var manager = new LoggingConfigurationManager(inner, new RecordingLogger(records));
        manager.MetadataAddress = null!;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => manager.GetBaseConfigurationAsync(CancellationToken.None));

        var record = Assert.Single(records);
        Assert.Contains("(unknown)", record.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailureLogUsesTheInnerAddressWhenWrapperHasNone()
    {
        var records = new List<(LogLevel Level, string Message)>();
        var inner = new ThrowingManager { MetadataAddress = "https://inner.example" };
        var manager = new LoggingConfigurationManager(inner, new RecordingLogger(records));
        manager.MetadataAddress = null!;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => manager.GetBaseConfigurationAsync(TestContext.Current.CancellationToken));

        var record = Assert.Single(records);
        Assert.Contains("https://inner.example", record.Message, StringComparison.Ordinal);
    }

    private sealed class ThrowingManager : BaseConfigurationManager, IConfigurationManager<OpenIdConnectConfiguration>
    {
        private static InvalidOperationException CreateException()
        {
            var inner = new IOException("IDX20807");
            inner.Data[HttpDocumentRetriever.StatusCode] = HttpStatusCode.BadRequest;
            return new InvalidOperationException("IDX20803", inner);
        }

        public override Task<BaseConfiguration> GetBaseConfigurationAsync(CancellationToken cancel)
            => Task.FromException<BaseConfiguration>(CreateException());

        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel)
            => Task.FromException<OpenIdConnectConfiguration>(CreateException());

        public override void RequestRefresh()
        {
        }
    }

    private sealed class RecordingLogger(List<(LogLevel Level, string Message)> records) : ILogger
    {
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => records.Add((logLevel, formatter(state, exception)));

        public bool IsEnabled(LogLevel logLevel) => true;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    }
}
