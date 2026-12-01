using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using VoidCore.AspNet.Routing;

namespace VoidCore.AspNet.Auth;

/// <summary>
/// Runs the framework's authorization result handling, then turns a redirect for a failed API request into a 401 or 403.
/// </summary>
internal sealed class ApiAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        await _default.HandleAsync(next, context, policy, authorizeResult).ConfigureAwait(false);

        if (authorizeResult.Succeeded || !ApiRoutes.IsApiRequest(context) || context.Response.HasStarted)
        {
            return;
        }

        // The handler only sets headers for a redirect, so the status can still be replaced. Responses that are already 401 or 403, with
        // headers such as WWW-Authenticate, are left alone.
        if (context.Response.StatusCode is >= 300 and < 400)
        {
            context.Response.StatusCode = authorizeResult.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            context.Response.Headers.Remove("Location");
        }
    }
}
