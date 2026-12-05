using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Server.HttpSys;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VoidCore.Model.Auth;
using VoidCore.Model.Guards;

namespace VoidCore.AspNet.Auth;

/// <summary>
/// Configuration for authentication and authorization.
/// </summary>
public static class AuthServiceCollectionExtensions
{
    /// <summary>
    /// Setup an authorization policy for a set of roles. These are used via AuthorizeAttributes. A user with any one
    /// of the allowed roles will be authorized for the policy. For example, a role can be an AD group name. Having
    /// any role within the policy will grant access. No policies is fine, for example when every endpoint only needs a signed-in user.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="authorizationSettings">Authorization settings from configuration</param>
    public static void AddAuthorizationPoliciesFromSettings(this IServiceCollection services, AuthorizationSettings authorizationSettings)
    {
        authorizationSettings.EnsureNotNull();

        services.AddAuthorization(options =>
        {
            foreach (var (key, value) in authorizationSettings.Policies)
            {
                options.AddPolicy(key, builder => builder.RequireRole(value));
            }
        });
    }

    /// <summary>
    /// Require authorization for every endpoint that doesn't say otherwise. Applies to MVC controllers, minimal APIs, the SPA fallback,
    /// health checks, and anything else mapped as an endpoint, so a new endpoint is protected by default and public endpoints opt out
    /// with <c>[AllowAnonymous]</c> or <c>AllowAnonymous()</c>. Endpoints with their own <c>[Authorize]</c> keep it.
    /// Requires <c>UseAuthentication()</c> and <c>UseAuthorization()</c> between <c>UseRouting()</c> and the endpoints. Middleware
    /// that isn't an endpoint, such as <c>UseStaticFiles()</c>, isn't covered. The dev-only anonymous filter that
    /// <see cref="AddWindowsAuthentication"/> adds doesn't bypass this policy.
    /// </summary>
    /// <param name="services">This service collection</param>
    /// <param name="policy">The name of a policy, such as one added by <see cref="AddAuthorizationPoliciesFromSettings"/>. When null, any
    /// authenticated user is allowed.</param>
    /// <exception cref="InvalidOperationException">The policy name wasn't registered, when the options are first used.</exception>
    public static void AddFallbackAuthorizationPolicy(this IServiceCollection services, string? policy = null)
    {
        services.AddAuthorization();

        // After every other configuration, so the named policy exists no matter the order of the calls that add it.
        services.PostConfigure<AuthorizationOptions>(options =>
        {
            options.FallbackPolicy = policy is null
                ? new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()
                : options.GetPolicy(policy) ?? throw new InvalidOperationException($"Authorization policy '{policy}' wasn't found. Add it before using it as the fallback policy.");
        });
    }

    /// <summary>
    /// Add a singleton accessor for the current web user. If no <see cref="AuthorizationSettings"/> are registered, the accessor uses
    /// empty settings, so the user is authorized for no named policies. Register your settings, for example with
    /// <c>AddSettingsSingleton&lt;AuthorizationSettings&gt;</c>, to report the policies the user satisfies.
    /// </summary>
    /// <param name="services">This service collection</param>
    public static void AddWebCurrentUserAccessor(this IServiceCollection services)
    {
        services.TryAddSingleton(new AuthorizationSettings());
        services.AddSingleton<ICurrentUserAccessor, WebCurrentUserAccessor>();
    }

    /// <summary>
    /// Make requests under <see cref="Routing.ApiRoutes.BasePath"/> that fail authorization return a plain 401 (not signed in) or 403
    /// (signed in without access), instead of the redirect to a sign-in or access-denied page that authentication handlers such as
    /// cookies and OpenID Connect send. A fetch from the SPA can't follow those redirects. Other requests, and challenges that
    /// already return 401 like Windows authentication, are unchanged. Works for any authentication scheme.
    /// </summary>
    /// <param name="services">This service collection</param>
    public static void AddApiAuthorizationStatusCodes(this IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ApiAuthorizationMiddlewareResultHandler>();
    }

    /// <summary>
    /// Add Windows Authentication. Used in Microsoft enterprise environments with Active Directory authentication.
    /// Adds an AllowAnonymousFilter when in Development for Kestrel, which only skips <c>AuthorizeFilter</c>s registered as MVC filters. It
    /// doesn't affect the authorization middleware, which enforces <c>[Authorize]</c> attributes and <see cref="AddFallbackAuthorizationPolicy"/>,
    /// so mark endpoints <c>[AllowAnonymous]</c> or skip the fallback policy in Development. Use Staging environment to test authorization.
    /// </summary>
    /// <param name="services">This service collection</param>
    /// <param name="environment">The hosting environment</param>
    public static void AddWindowsAuthentication(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddAuthentication(HttpSysDefaults.AuthenticationScheme);

        if (environment.IsDevelopment())
        {
            services.AddControllers(options => options.Filters.Add(new AllowAnonymousFilter()));
        }
    }
}
