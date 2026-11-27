using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using System.Text.RegularExpressions;
using VoidCore.Model.Guards;

namespace VoidCore.AspNet.Security;

/// <summary>
/// Configuration for security.
/// </summary>
public static partial class SecurityApplicationBuilderExtensions
{
    /// <summary>
    /// Setup secure transport using HTTPS and HSTS. HSTS is disabled in development environments or when running on
    /// localhost, 127.0.0.1, or [::1].
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="environment">The hosting environment</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseSecureTransport(this IApplicationBuilder app, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment())
        {
            app.UseHsts();
        }

        return app.UseHttpsRedirection();
    }

    /// <summary>
    /// Set a Content Security Policy header on the HTTP response.
    /// See for directives and their uses: https://developer.mozilla.org/en-US/docs/Web/HTTP/Headers/Content-Security-Policy
    /// Use https://csp-evaluator.withgoogle.com/ to evaluate your CSP.
    /// Denies unsafe content from being rendered on the page.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="builder">A callback to configure header options.</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseContentSecurityPolicy(this IApplicationBuilder app, Action<CspOptionsBuilder> builder)
    {
        builder.EnsureNotNull();

        return app.UseMiddleware<CspMiddleware>(builder);
    }

    /// <summary>
    /// Sets the Reporting-Endpoints header on the HTTP response with named endpoints that reports can be sent to.
    /// Reference an endpoint name from other headers, for example the report-to directive of a Content Security Policy.
    /// See https://developer.mozilla.org/en-US/docs/Web/HTTP/Headers/Reporting-Endpoints for more information.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="endpoints">Dictionary mapping endpoint names to the URL reports are sent to. A name can have only one URL. The URL can be
    /// absolute or relative to the page (such as "/csp-reports"), but browsers only send reports to secure (https) endpoints. Names use lowercase letters, digits, and _ - . *
    /// Example: { "csp-endpoint": "https://example.com/csp-reports" }</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    /// <exception cref="ArgumentException">An endpoint name or URL is invalid</exception>
    public static IApplicationBuilder UseReportingEndpoints(this IApplicationBuilder app, IReadOnlyDictionary<string, string> endpoints)
    {
        endpoints.EnsureNotNull();

        foreach (var (name, url) in endpoints)
        {
            if (!ReportingEndpointNameRegex().IsMatch(name))
            {
                throw new ArgumentException($"'{name}' is not a valid reporting endpoint name. Use lowercase letters, digits, and _ - . *", nameof(endpoints));
            }

            // The value is a quoted structured field string, so only printable ASCII without quotes or backslashes is allowed. Other characters must be percent-encoded.
            if (!Uri.IsWellFormedUriString(url, UriKind.RelativeOrAbsolute) || url.Any(c => c is < ' ' or > '~' or '"' or '\\'))
            {
                throw new ArgumentException($"The URL for reporting endpoint '{name}' must be a valid, percent-encoded absolute or relative URL.", nameof(endpoints));
            }
        }

        var reportingEndpoints = string.Join(", ", endpoints.Select(endpoint => $"{endpoint.Key}=\"{endpoint.Value}\""));

        return app.Use((context, next) =>
        {
            context.Response.Headers["Reporting-Endpoints"] = reportingEndpoints;
            return next();
        });
    }

    [GeneratedRegex("^[a-z*][a-z0-9_.*-]*$", RegexOptions.None, 1000)]
    private static partial Regex ReportingEndpointNameRegex();

    /// <summary>
    /// Set an X-Content-Type-Options header to nosniff on the HTTP response. Prevents browsers from sniffing MIME types and trying execute
    /// content that should not be executable. This can prevent XSS in some browsers from malicious user-uploaded files such as images.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseXContentTypeOptionsNoSniff(this IApplicationBuilder app)
    {
        return app.Use((context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return next();
        });
    }

    /// <summary>
    /// Sets the X-Frame-Options header to prevent clickjacking attacks by ensuring your content is not embedded into other sites via iframe.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="option">The X-Frame-Options value (DENY, SAMEORIGIN, or ALLOW-FROM)</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseXFrameOptions(this IApplicationBuilder app, string option = "SAMEORIGIN")
    {
        option.EnsureNotNull();

        return app.Use((context, next) =>
        {
            context.Response.Headers["X-Frame-Options"] = option;
            return next();
        });
    }

    /// <summary>
    /// Sets the Permissions-Policy header to control which browser features and APIs can be used in the application.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="policy">The permissions policy directives</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UsePermissionsPolicy(this IApplicationBuilder app, string policy)
    {
        policy.EnsureNotNull();

        return app.Use((context, next) =>
        {
            context.Response.Headers["Permissions-Policy"] = policy;
            return next();
        });
    }

    /// <summary>
    /// Sets the Referrer-Policy header to control how much referrer information should be included with requests.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="policy">The referrer policy (e.g., "no-referrer", "strict-origin-when-cross-origin")</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseReferrerPolicy(this IApplicationBuilder app, string policy = "strict-origin-when-cross-origin")
    {
        policy.EnsureNotNull();

        return app.Use((context, next) =>
        {
            context.Response.Headers["Referrer-Policy"] = policy;
            return next();
        });
    }

    /// <summary>
    /// Sets the Cross-Origin-Embedder-Policy header to control resource loading.
    /// https://developer.mozilla.org/en-US/docs/Web/HTTP/Headers/Cross-Origin-Embedder-Policy
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="policy">The policy value (e.g., "require-corp")</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseCrossOriginEmbedderPolicy(this IApplicationBuilder app, string policy = "require-corp")
    {
        policy.EnsureNotNull();

        return app.Use((context, next) =>
        {
            context.Response.Headers["Cross-Origin-Embedder-Policy"] = policy;
            return next();
        });
    }

    /// <summary>
    /// Sets the Cross-Origin-Opener-Policy header to control window references.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="policy">The policy value (e.g., "same-origin")</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseCrossOriginOpenerPolicy(this IApplicationBuilder app, string policy = "same-origin")
    {
        policy.EnsureNotNull();

        return app.Use((context, next) =>
        {
            context.Response.Headers["Cross-Origin-Opener-Policy"] = policy;
            return next();
        });
    }

    /// <summary>
    /// Sets the Cross-Origin-Resource-Policy header to prevent certain resources from being loaded by other origins.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <param name="policy">The policy value (e.g., "same-origin", "same-site", "cross-origin")</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseCrossOriginResourcePolicy(this IApplicationBuilder app, string policy = "same-origin")
    {
        policy.EnsureNotNull();

        return app.Use((context, next) =>
        {
            context.Response.Headers["Cross-Origin-Resource-Policy"] = policy;
            return next();
        });
    }

    /// <summary>
    /// Applies all recommended security headers with fairly strict defaults.
    /// Includes: X-Content-Type-Options, X-Frame-Options, Referrer-Policy,
    /// Permissions-Policy, Cross-Origin-Embedder-Policy, Cross-Origin-Opener-Policy,
    /// and Cross-Origin-Resource-Policy. Be sure to also set Content-Security-Policy
    /// with UseContentSecurityPolicy.
    /// </summary>
    /// <param name="app">This IApplicationBuilder</param>
    /// <returns>The ApplicationBuilder for chaining.</returns>
    public static IApplicationBuilder UseRecommendedSecurityHeaders(this IApplicationBuilder app)
    {
        return app.UseXContentTypeOptionsNoSniff()
                 .UseXFrameOptions("DENY")
                 .UseReferrerPolicy("no-referrer")
                 .UsePermissionsPolicy("camera=(), microphone=(), geolocation=()")
                 .UseCrossOriginEmbedderPolicy()
                 .UseCrossOriginOpenerPolicy()
                 .UseCrossOriginResourcePolicy();
    }
}
