using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Encodings.Web;
using VoidCore.AspNet.Auth;
using Xunit;

namespace VoidCore.Test.AspNet.Auth;

public class ApiAuthorizationStatusCodesTests
{
    [Fact]
    public async Task Without_the_helper_a_failed_api_request_is_redirected()
    {
        using var client = await CreateClient(useApiStatusCodes: false);

        var challenged = await client.GetAsync(new Uri("/api/fallback-test", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, challenged.StatusCode);
    }

    [Fact]
    public async Task Api_requests_get_401_when_not_signed_in_and_403_without_access()
    {
        using var client = await CreateClient(useApiStatusCodes: true);

        var challenged = await client.GetAsync(new Uri("/api/fallback-test", UriKind.Relative));
        var forbidden = await Send(client, "/api/fallback-test", role: "viewer");

        Assert.Equal(HttpStatusCode.Unauthorized, challenged.StatusCode);
        Assert.Null(challenged.Headers.Location);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Null(forbidden.Headers.Location);
    }

    [Fact]
    public async Task Page_requests_still_redirect_and_allowed_api_requests_still_succeed()
    {
        using var client = await CreateClient(useApiStatusCodes: true);

        var page = await client.GetAsync(new Uri("/page", UriKind.Relative));
        var allowed = await Send(client, "/api/fallback-test", role: "admin");
        var anonymousApi = await client.GetAsync(new Uri("/api/fallback-test/public", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, page.StatusCode);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(HttpStatusCode.OK, anonymousApi.StatusCode);
    }

    private static Task<HttpResponseMessage> Send(HttpClient client, string path, string role)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(path, UriKind.Relative));
        request.Headers.Add(TestAuthHandler.UserHeader, "user");
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        return client.SendAsync(request);
    }

    private static async Task<HttpClient> CreateClient(bool useApiStatusCodes)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(webHost => webHost
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddControllers().AddApplicationPart(typeof(ApiAuthorizationStatusCodesTests).Assembly);
                    services.AddRouting();
                    services.AddAuthentication(TestAuthHandler.SchemeName).AddScheme<AuthenticationSchemeOptions, RedirectingTestAuthHandler>(TestAuthHandler.SchemeName, null);
                    services.AddAuthorizationPoliciesFromSettings(new AuthorizationSettings { Policies = new() { ["Admin"] = ["admin"] } });
                    services.AddFallbackAuthorizationPolicy("Admin");

                    if (useApiStatusCodes)
                    {
                        services.AddApiAuthorizationStatusCodes();
                    }
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseAuthentication();
                    app.UseAuthorization();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapControllers();
                        endpoints.MapGet("/page", () => "ok");
                    });
                }))
            .StartAsync();

        return host.GetTestClient();
    }
}

// Like the cookie and OpenID Connect handlers, this answers challenges and forbids with a redirect.
internal sealed class RedirectingTestAuthHandler : TestAuthHandler
{
    public RedirectingTestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Redirect("/sign-in");
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.Redirect("/access-denied");
        return Task.CompletedTask;
    }
}
