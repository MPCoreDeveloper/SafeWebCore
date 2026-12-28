namespace SafeWebCore.RequestBlocking.Attributes;

/// <summary>
/// Marks an endpoint as exempt from request blocking, for example a public webhook that must stay reachable
/// from any country.
/// </summary>
/// <remarks>
/// <code>
/// app.MapPost("/webhooks/partner", HandleAsync).WithMetadata(new SkipRequestBlockingAttribute());
/// </code>
/// The exclusion is evaluated before every rule and only affects the endpoint it is attached to.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class SkipRequestBlockingAttribute : Attribute;
