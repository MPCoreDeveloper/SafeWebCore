using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using SafeWebCore.FraudDetection.Extensions;
using SafeWebCore.FraudDetection.RequestBlocking.Infrastructure;
using SafeWebCore.FraudDetection.RequestBlocking.Options;
using SafeWebCore.RequestBlocking.Extensions;

namespace SafeWebCore.FraudDetection.RequestBlocking.Extensions;

/// <summary>
/// Extension methods for registering the fraud-to-ban bridge.
/// </summary>
/// <remarks>
/// The bridge registers <c>SafeWebCore.RequestBlocking</c> services (idempotent) because it bans through
/// <c>IIpBanStore</c>, but it does <b>not</b> register <c>SafeWebCore.FraudDetection</c>: call
/// <c>AddSafeWebCoreFraudDetection(...)</c> yourself, so the detector's own options stay an explicit choice.
/// </remarks>
public static class FraudBanBridgeServiceCollectionExtensions
{
    /// <summary>
    /// Registers the bridge with the <see cref="FraudBanBridgeOptions"/> defaults.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddFraudBanBridge(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<FraudBanBridgeOptions>().ValidateOnStart();
        return AddBridgeCore(services);
    }

    /// <summary>
    /// Registers the bridge and configures <see cref="FraudBanBridgeOptions"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configuration delegate.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddFraudBanBridge(
        this IServiceCollection services,
        Action<FraudBanBridgeOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services
            .AddOptions<FraudBanBridgeOptions>()
            .Configure(configure)
            .ValidateOnStart();

        return AddBridgeCore(services);
    }

    /// <summary>
    /// Registers the bridge and binds <see cref="FraudBanBridgeOptions"/> from configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <param name="sectionName">Configuration section path.</param>
    /// <returns>The service collection for chaining.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("ApiDesign", "RS0027", Justification = "Preserves the option to bind from a custom section together with the parameterless overload.")]
    public static IServiceCollection AddFraudBanBridge(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = FraudBanBridgeOptions.DefaultSectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

        services
            .AddOptions<FraudBanBridgeOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateOnStart();

        return AddBridgeCore(services);
    }

    private static IServiceCollection AddBridgeCore(IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<FraudBanBridgeOptions>, FraudBanBridgeOptionsValidator>());

        // The ban store and its options live in the blocking package; AddSafeWebCoreRequestBlocking is idempotent.
        services.AddSafeWebCoreRequestBlocking();

        // AddFraudEventSink appends to the detector's dispatcher; registering it here keeps the order irrelevant.
        services.AddFraudEventSink<FraudBanEventSink>();

        return services;
    }
}
