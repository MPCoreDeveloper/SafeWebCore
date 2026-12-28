using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Redis.Options;

namespace SafeWebCore.RequestBlocking.Redis.Infrastructure;

/// <summary>
/// Validates <see cref="RedisBanStoreOptions"/> at startup, so a shared ban store that silently keys every site
/// differently — or caches for an hour — fails before it is deployed.
/// </summary>
public sealed class RedisBanStoreOptionsValidator : IValidateOptions<RedisBanStoreOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, RedisBanStoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.KeyPrefix))
        {
            failures.Add(
                "KeyPrefix must not be empty, otherwise the store writes bare keys into your Redis database. " +
                "Fix: use a prefix such as 'safewebcore:blocking:'.");
        }

        if (options.LocalCacheDuration < TimeSpan.Zero || options.LocalCacheDuration > TimeSpan.FromMinutes(5))
        {
            failures.Add(
                $"LocalCacheDuration {options.LocalCacheDuration} is outside 0 to 5 minutes. " +
                "Fix: use a short window such as 00:00:02, or zero to read Redis on every request.");
        }

        if (options.Database is < 0)
        {
            failures.Add(
                $"Database {options.Database} is not a Redis database index. " +
                "Fix: use 0 or higher, or leave it empty for the connection's default database.");
        }

        if (options.MaxCachedAddresses < 1)
        {
            failures.Add(
                $"MaxCachedAddresses {options.MaxCachedAddresses} must be at least 1. " +
                "Fix: use a value such as 10000.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
