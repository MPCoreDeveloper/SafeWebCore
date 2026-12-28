using Microsoft.Extensions.Logging;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Models;

namespace SafeWebCore.RequestBlocking.Infrastructure;

/// <summary>
/// Default sink that logs blocked requests at Information level.
/// </summary>
/// <remarks>
/// Registered automatically; it produces output only when the application's logging configuration allows
/// Information for this category. Add your own <see cref="IBlockedRequestSink"/> for SIEM, mail or webhook delivery.
/// </remarks>
internal sealed partial class LoggingBlockedRequestSink(ILogger<LoggingBlockedRequestSink> logger) : IBlockedRequestSink
{
    /// <inheritdoc />
    public void OnBlockedRequest(BlockedRequestEvent blockedRequest)
    {
        ArgumentNullException.ThrowIfNull(blockedRequest);

        if (!logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        var reason = blockedRequest.Reason.ToString();
        var ipAddress = blockedRequest.IpAddress ?? "unknown";
        var method = blockedRequest.Method;
        var path = blockedRequest.Path;
        var countryCode = blockedRequest.CountryCode ?? "unknown";

        LogBlockedRequest(logger, reason, ipAddress, method, path, countryCode);
    }

    [LoggerMessage(
        EventId = 3001,
        Level = LogLevel.Information,
        Message = "RequestBlocked Reason={Reason} IpAddress={IpAddress} Method={Method} Path={Path} Country={CountryCode}")]
    private static partial void LogBlockedRequest(
        ILogger logger,
        string reason,
        string ipAddress,
        string method,
        string path,
        string countryCode);
}
