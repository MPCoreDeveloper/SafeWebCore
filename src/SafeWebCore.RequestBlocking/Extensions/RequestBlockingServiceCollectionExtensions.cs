using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SafeWebCore.RequestBlocking.Abstractions;
using SafeWebCore.RequestBlocking.Infrastructure;
using SafeWebCore.RequestBlocking.Options;

namespace SafeWebCore.RequestBlocking.Extensions;

/// <summary>
/// Extension methods for registering SafeWebCore request blocking.
/// </summary>
public static class RequestBlockingServiceCollectionExtensions
{
    /// <summary>
    /// Registers request blocking with the <see cref="RequestBlockingOptions"/> defaults.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSafeWebCoreRequestBlocking(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<RequestBlockingOptions>().ValidateOnStart();
        return AddRequestBlockingCore(services);
    }

    /// <summary>
    /// Registers request blocking and binds <see cref="RequestBlockingOptions"/> from configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <param name="sectionName">Configuration section path.</param>
    /// <returns>The service collection for chaining.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("ApiDesign", "RS0027", Justification = "Preserves the option to bind from a custom section together with the parameterless overload.")]
    public static IServiceCollection AddSafeWebCoreRequestBlocking(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = RequestBlockingOptions.DefaultSectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

        services
            .AddOptions<RequestBlockingOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateOnStart();

        return AddRequestBlockingCore(services);
    }

    /// <summary>
    /// Registers request blocking and configures <see cref="RequestBlockingOptions"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configuration delegate.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSafeWebCoreRequestBlocking(
        this IServiceCollection services,
        Action<RequestBlockingOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services
            .AddOptions<RequestBlockingOptions>()
            .Configure(configure)
            .ValidateOnStart();

        return AddRequestBlockingCore(services);
    }

    /// <summary>
    /// Registers the <see cref="IClientCountryResolver"/> used by country rules, replacing the default
    /// resolver that never resolves a country.
    /// </summary>
    /// <typeparam name="TResolver">The resolver implementation type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSafeWebCoreRequestBlockingCountryResolver<TResolver>(this IServiceCollection services)
        where TResolver : class, IClientCountryResolver
    {
        ArgumentNullException.ThrowIfNull(services);

        services.Replace(ServiceDescriptor.Singleton<IClientCountryResolver, TResolver>());
        return services;
    }

    /// <summary>
    /// Registers an additional <see cref="IBlockedRequestSink"/> that receives every blocked request.
    /// </summary>
    /// <typeparam name="TSink">The sink implementation type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddBlockedRequestSink<TSink>(this IServiceCollection services)
        where TSink : class, IBlockedRequestSink
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IBlockedRequestSink, TSink>());
        return services;
    }

    private static IServiceCollection AddRequestBlockingCore(IServiceCollection services)
    {
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<RequestBlockingOptions>, RequestBlockingOptionsValidator>());
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.TryAddSingleton<IIpBanStore>(static sp =>
            new InMemoryIpBanStore(sp.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<RequestBlockingMetrics>();
        services.TryAddSingleton<BlockedRequestDispatcher>();
        services.TryAddSingleton<IClientCountryResolver, NullClientCountryResolver>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IBlockedRequestSink, LoggingBlockedRequestSink>());

        // The middleware is convention-based (its constructor takes the next RequestDelegate), so it is created by
        // UseMiddleware<T>() via ActivatorUtilities. Registering it here instead would make the DI container try to
        // resolve RequestDelegate and fail under ValidateOnBuild in Development.
        return services;
    }
}
