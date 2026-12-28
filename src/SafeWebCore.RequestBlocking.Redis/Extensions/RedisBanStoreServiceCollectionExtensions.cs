using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Redis.Infrastructure;
using SafeWebCore.RequestBlocking.Redis.Options;
using StackExchange.Redis;

namespace SafeWebCore.RequestBlocking.Redis.Extensions;

/// <summary>
/// Extension methods that replace the process-local ban store with the Redis one.
/// </summary>
/// <remarks>
/// Every overload removes whatever <see cref="IIpBanStore"/> was registered before and registers
/// <see cref="RedisIpBanStore"/> as the single store, so the order relative to
/// <c>AddSafeWebCoreRequestBlocking</c> does not matter.
/// </remarks>
public static class RedisBanStoreServiceCollectionExtensions
{
    /// <summary>
    /// Uses Redis for <see cref="IIpBanStore"/> with the default store options and an
    /// <see cref="IConnectionMultiplexer"/> that is already registered.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSafeWebCoreRequestBlockingRedisStore(this IServiceCollection services)
        => AddStore(services, configure: null, redisConfiguration: null);

    /// <summary>
    /// Uses Redis for <see cref="IIpBanStore"/>, configuring the store, with an <see cref="IConnectionMultiplexer"/>
    /// that is already registered.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Store configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSafeWebCoreRequestBlockingRedisStore(
        this IServiceCollection services,
        Action<RedisBanStoreOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        return AddStore(services, configure, redisConfiguration: null);
    }

    /// <summary>
    /// Uses Redis for <see cref="IIpBanStore"/> and registers a <see cref="ConnectionMultiplexer"/> for the given
    /// configuration string (for example <c>redis.example.internal:6380,ssl=true,abortConnect=false</c>).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="redisConfiguration">The StackExchange.Redis configuration string.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// The connection is opened lazily, on the first resolution of <see cref="IIpBanStore"/>, and fails fast when the
    /// server cannot be reached unless the configuration sets <c>abortConnect=false</c>.
    /// </remarks>
    public static IServiceCollection AddSafeWebCoreRequestBlockingRedisStore(
        this IServiceCollection services,
        string redisConfiguration)
        => AddStore(services, configure: null, redisConfiguration);

    /// <summary>
    /// Uses Redis for <see cref="IIpBanStore"/>, configures the store, and registers a
    /// <see cref="ConnectionMultiplexer"/> for the given configuration string.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="redisConfiguration">The StackExchange.Redis configuration string.</param>
    /// <param name="configure">Store configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSafeWebCoreRequestBlockingRedisStore(
        this IServiceCollection services,
        string redisConfiguration,
        Action<RedisBanStoreOptions> configure)
        => AddStore(services, configure, redisConfiguration);

    /// <summary>
    /// Uses Redis for <see cref="IIpBanStore"/> and binds <see cref="RedisBanStoreOptions"/> from configuration.
    /// The <see cref="IConnectionMultiplexer"/> must already be registered.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <param name="sectionName">Configuration section path.</param>
    /// <returns>The service collection for chaining.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("ApiDesign", "RS0027", Justification = "Preserves the option to bind from a custom section; this is the only overload with an optional parameter.")]
    public static IServiceCollection AddSafeWebCoreRequestBlockingRedisStore(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = RedisBanStoreOptions.DefaultSectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

        services
            .AddOptions<RedisBanStoreOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateOnStart();

        return ReplaceBanStore(services);
    }

    private static IServiceCollection AddStore(
        IServiceCollection services,
        Action<RedisBanStoreOptions>? configure,
        string? redisConfiguration)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (redisConfiguration is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(redisConfiguration);
            services.TryAddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConfiguration));
        }

        var builder = services.AddOptions<RedisBanStoreOptions>().ValidateOnStart();

        if (configure is not null)
        {
            builder.Configure(configure);
        }

        return ReplaceBanStore(services);
    }

    private static IServiceCollection ReplaceBanStore(IServiceCollection services)
    {
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<RedisBanStoreOptions>, RedisBanStoreOptionsValidator>());

        // The Redis store replaces the process-local one, whichever order the two registrations happen in.
        services.RemoveAll<IIpBanStore>();
        services.AddSingleton<IIpBanStore, RedisIpBanStore>();

        return services;
    }
}
