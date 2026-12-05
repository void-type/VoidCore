using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VoidCore.Model.Guards;
using VoidCore.Model.Text;

namespace VoidCore.AspNet.Routing;

/// <summary>
/// Configuration for SPA routing and exception handling.
/// </summary>
public static class RoutingApplicationBuilderExtensions
{
    /// <summary>
    /// Setup exception handling for both MVC view endpoints and API endpoints.
    /// Page exceptions in development will show the Developer Exception Page. In non-development they redirect to /error/500, and
    /// non-success status codes redirect to /error/{statusCode}.
    /// Exceptions under /api are returned as a 500 <see cref="ProblemDetails"/> (application/problem+json) written by the framework's
    /// <see cref="IProblemDetailsService"/>, so register it with <c>services.AddProblemDetails()</c> and customize it there, for example
    /// with <c>CustomizeProblemDetails</c>. In development the response describes the exception. The exception is always logged by the
    /// framework. A controller action needs <see cref="ApiControllerAttribute"/> for its exception to get this body (derive from
    /// <see cref="ApiControllerBase"/>); without it the response is an empty 500. Other API responses with an error status code and no
    /// body, such as a request that matches no route, a 401 or a 403, also get a <see cref="ProblemDetails"/> body, so an API client never
    /// has to handle an empty error.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="environment">The hosting environment</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    /// <exception cref="InvalidOperationException">AddProblemDetails wasn't called on the service collection</exception>
    public static IApplicationBuilder UseSpaExceptionPage(this IApplicationBuilder app, IHostEnvironment environment)
    {
        app.EnsureNotNull();
        environment.EnsureNotNull();

        if (app.ApplicationServices.GetService<IProblemDetailsService>() is null)
        {
            throw new InvalidOperationException("UseSpaExceptionPage returns API exceptions as ProblemDetails. Call services.AddProblemDetails() when configuring services.");
        }

        // The developer page also writes ProblemDetails, with the exception, to API clients that don't ask for HTML.
        if (environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseWhen(ApiRoutes.IsApiRequest, apiBuilder => apiBuilder.UseExceptionHandler());
            app.UseWhen(IsPageRequest, pageBuilder => pageBuilder.UseExceptionHandler("/error/500"));
        }

        // Handle page non-success status codes with empty bodies.
        app.UseWhen(IsPageRequest, pageBuilder => pageBuilder.UseStatusCodePagesWithReExecute("/error/{0}"));

        // Give API non-success status codes with empty bodies a ProblemDetails body, like the one a controller returns for
        // NotFound(). They have no controller to write it: an unmatched route, a wrong method, or a 401 or 403 from authorization.
        app.UseWhen(ApiRoutes.IsApiRequest, apiBuilder => apiBuilder.UseStatusCodePages());

        return app;
    }

    private static bool IsPageRequest(HttpContext context)
    {
        return !ApiRoutes.IsApiRequest(context);
    }

    /// <summary>
    /// Map all SPA endpoint controllers. Requests under /api that don't match a controller aren't sent to the SPA, so they get a 404
    /// <see cref="ProblemDetails"/> (written by <see cref="UseSpaExceptionPage"/>), including requests with the wrong method or an
    /// unsupported content type, which the fallback endpoint turns into a 404 instead of a 405 or 415. Other unmatched requests fall back to
    /// HomeController.Index so client-side routes work.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseSpaEndpoints(this IApplicationBuilder app)
    {
        return app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
            endpoints.MapFallbackToController(_spaFallbackPattern, "Index", "Home");
        });
    }

    // The default fallback pattern, {*path:nonfile}, that doesn't match "api" or anything under "api/". The empty default gives the
    // root path a value for the regex to check.
    private static readonly string _spaFallbackPattern = $"{{*path:nonfile:regex(^(?!{ApiRoutes.BasePath.Trim('/')}(/|$)).*)=}}";

    /// <summary>
    /// If AlwaysOn user agent is detected, we will return a simple response.
    /// </summary>
    /// <param name="app">The app for method chaining</param>
    /// <param name="userAgent">The UserAgent name to short circuit requests from.</param>
    public static IApplicationBuilder UseAlwaysOnShortCircuit(this IApplicationBuilder app, string userAgent = "AlwaysOn")
    {
        return app.Use(async (context, next) =>
        {
            if (context.Request.Headers.UserAgent.ToString().EqualsIgnoreCase(userAgent))
            {
                await context.Response.WriteAsync("Awake", context.RequestAborted);
                return;
            }

            await next.Invoke();
        });
    }
}
