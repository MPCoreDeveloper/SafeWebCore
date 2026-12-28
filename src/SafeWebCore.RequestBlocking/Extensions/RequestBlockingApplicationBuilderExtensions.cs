using Microsoft.AspNetCore.Builder;
using SafeWebCore.RequestBlocking.Middleware;

namespace SafeWebCore.RequestBlocking.Extensions;

/// <summary>
/// Extension methods that add request blocking to the ASP.NET Core pipeline.
/// </summary>
public static class RequestBlockingApplicationBuilderExtensions
{
    /// <summary>
    /// Adds the request-blocking middleware to the pipeline. Register it as early as possible — after
    /// exception handling and forwarded headers — so blocked traffic does the least possible work.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseSafeWebCoreRequestBlocking(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.UseMiddleware<RequestBlockingMiddleware>();
    }
}
