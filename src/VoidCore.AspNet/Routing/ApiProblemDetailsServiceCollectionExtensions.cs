using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace VoidCore.AspNet.Routing;

/// <summary>
/// Configuration for ProblemDetails responses from API controllers.
/// </summary>
public static class ApiProblemDetailsServiceCollectionExtensions
{
    /// <summary>
    /// Register ProblemDetails like the framework's <c>AddProblemDetails()</c>, which <see cref="RoutingApplicationBuilderExtensions.UseSpaExceptionPage"/>
    /// requires, and tidy the 400 <see cref="ValidationProblemDetails"/> that <see cref="ApiControllerAttribute"/> returns for a request that can't be bound.
    /// <list type="bullet">
    /// <item>An unreadable body no longer also reports that the body parameter (for example <c>request</c>) is required. That error only
    /// repeats the real one. When it is the only error, it stays.</item>
    /// <item>Outside development, the JSON parser's messages for keys under <c>$</c> (such as <c>$.id</c>) are replaced with
    /// "The value is not valid." or, for the whole body, "The request body is not valid." The parser messages name internal types and
    /// positions. The keys stay, so a client can still show the error next to the field, and the framework still logs the details.</item>
    /// </list>
    /// Everything else, like the <c>errors</c> of properties that failed validation, is unchanged. It also lets a request with a content
    /// type other than <c>multipart/form-data</c> reach an action with an <c>IFormFile</c> parameter, instead of the 404 that the SPA
    /// fallback of <c>UseSpaEndpoints</c> would otherwise cause (see <c>SuppressConsumesConstraintForFormFileParameters</c>). It can be
    /// called before or after
    /// <c>AddControllers()</c>, because it runs after the other configuration of <c>ApiBehaviorOptions</c>. To use your own
    /// <c>InvalidModelStateResponseFactory</c> instead, set it with <c>services.PostConfigure&lt;ApiBehaviorOptions&gt;(...)</c> after this call.
    /// </summary>
    /// <param name="services">This service collection</param>
    /// <param name="configure">Optional ProblemDetails configuration, the same as the framework's <c>AddProblemDetails(configure)</c>.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services, Action<ProblemDetailsOptions>? configure = null)
    {
        if (configure is null)
        {
            services.AddProblemDetails();
        }
        else
        {
            services.AddProblemDetails(configure);
        }

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<ApiBehaviorOptions>, ApiProblemDetailsBehaviorSetup>());

        return services;
    }
}
