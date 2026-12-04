using Microsoft.AspNetCore.Http;

namespace VoidCore.AspNet.Health;

/// <summary>
/// Ready-made policies for the <c>includeDetails</c> parameter of <see cref="HealthCheckEndpointExtensions.MapHealthEndpoint"/>.
/// </summary>
public static class HealthCheckDetails
{
    /// <summary>
    /// Include each check's description and exception message for signed-in users only. Anonymous monitors still get the status of each check.
    /// Use this once the app has authentication.
    /// </summary>
    public static Func<HttpContext, bool> AuthenticatedUsers { get; } = context => context.User.Identity?.IsAuthenticated == true;

    /// <summary>
    /// Include each check's description and exception message for every caller. These can expose server and database details, so use this
    /// only for an app without authentication, and switch to <see cref="AuthenticatedUsers"/> once there is some.
    /// </summary>
    public static Func<HttpContext, bool> Everyone { get; } = _ => true;
}
