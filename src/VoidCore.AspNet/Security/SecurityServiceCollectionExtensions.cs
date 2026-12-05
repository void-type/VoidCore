using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace VoidCore.AspNet.Security;

/// <summary>
/// Configuration for security.
/// </summary>
public static class SecurityServiceCollectionExtensions
{
    /// <summary>
    /// Setup HttpsRedirection and HSTS for secure transport.
    /// Setup Antiforgery token and filters for all non-GET requests. A request that fails validation gets a 400 <c>ProblemDetails</c>
    /// that names the cause (see <see cref="AntiforgeryFailureResultFilter"/>), not a generic "Bad Request".
    /// <para>
    /// The token protects requests that a browser authenticates on its own, like cookies. A caller that isn't a browser session, such as
    /// one that sends an API key or a bearer token, has nothing to forge and can't be given a token, so mark its controller or action with
    /// <c>[IgnoreAntiforgeryToken]</c>. The automatic validation respects it.
    /// </para>
    /// </summary>
    /// <param name="services">This service collection</param>
    /// <param name="environment">The hosting environment</param>
    public static void AddSpaSecurityServices(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddControllersWithViews(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            options.Filters.Add(new AntiforgeryFailureResultFilter());
        });

        services.AddAntiforgery(options => options.HeaderName = SecurityConstants.AntiforgeryTokenHeaderName);

        if (!environment.IsDevelopment())
        {
            services.AddHsts(options =>
            {
                options.MaxAge = TimeSpan.FromDays(365);
                options.IncludeSubDomains = true;
            });
        }
    }
}
