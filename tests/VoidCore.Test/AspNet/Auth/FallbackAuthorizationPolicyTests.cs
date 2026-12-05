using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using VoidCore.AspNet.Auth;
using VoidCore.AspNet.Routing;
using VoidCore.Model.Auth;
using Xunit;

namespace VoidCore.Test.AspNet.Auth;

public class FallbackAuthorizationPolicyTests
{
    [Theory]
    [InlineData("/api/fallback-test")]
    [InlineData("/minimal")]
    [InlineData("/health")]
    [InlineData("/client/route")]
    public async Task Every_kind_of_endpoint_requires_an_authenticated_user_by_default(string path)
    {
        using var client = await CreateClient(policy: null);

        var anonymous = await client.GetAsync(new Uri(path, UriKind.Relative));
        var signedIn = await Send(client, path, user: "user");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
    }

    [Fact]
    public async Task Endpoints_can_opt_out_with_AllowAnonymous()
    {
        using var client = await CreateClient(policy: null);

        var controller = await client.GetAsync(new Uri("/api/fallback-test/public", UriKind.Relative));
        var minimal = await client.GetAsync(new Uri("/minimal-public", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, controller.StatusCode);
        Assert.Equal(HttpStatusCode.OK, minimal.StatusCode);
    }

    [Fact]
    public async Task A_named_policy_checks_the_roles_of_the_user()
    {
        using var client = await CreateClient(policy: "Admin");

        var anonymous = await client.GetAsync(new Uri("/minimal", UriKind.Relative));
        var wrongRole = await Send(client, "/minimal", user: "user", role: "viewer");
        var rightRole = await Send(client, "/minimal", user: "user", role: "admin");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, wrongRole.StatusCode);
        Assert.Equal(HttpStatusCode.OK, rightRole.StatusCode);
    }

    [Fact]
    public async Task An_unknown_policy_name_fails_when_the_options_are_used()
    {
        var services = new ServiceCollection();
        services.AddFallbackAuthorizationPolicy("Missing");
        using var provider = services.BuildServiceProvider();

        var exception = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IOptions<AuthorizationOptions>>().Value);

        Assert.Contains("Missing", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Authorization_settings_with_no_policies_are_accepted()
    {
        var services = new ServiceCollection();
        services.AddAuthorizationPoliciesFromSettings(new AuthorizationSettings());
        services.AddFallbackAuthorizationPolicy();
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<AuthorizationOptions>>().Value;

        Assert.NotNull(options.FallbackPolicy);
    }

    [Fact]
    public void The_current_user_accessor_works_without_registered_authorization_settings()
    {
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IUserNameFormatStrategy, EmailUserNameFormatStrategy>();
        services.AddWebCurrentUserAccessor();
        using var provider = services.BuildServiceProvider();

        var accessor = provider.GetRequiredService<ICurrentUserAccessor>();

        Assert.Equal("Unknown", accessor.GetUserName());
    }

    private static Task<HttpResponseMessage> Send(HttpClient client, string path, string user, string? role = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(path, UriKind.Relative));
        request.Headers.Add(TestAuthHandler.UserHeader, user);

        if (role is not null)
        {
            request.Headers.Add(TestAuthHandler.RoleHeader, role);
        }

        return client.SendAsync(request);
    }

    private static async Task<HttpClient> CreateClient(string? policy)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(webHost => webHost
                .UseTestServer()
                .ConfigureServices(services => ConfigureServices(services, policy))
                .Configure(ConfigurePipeline))
            .StartAsync();

        return host.GetTestClient();
    }

    private static void ConfigureServices(IServiceCollection services, string? policy)
    {
        services.AddControllers().AddApplicationPart(typeof(FallbackAuthorizationPolicyTests).Assembly);
        services.AddRouting();
        services.AddHealthChecks();
        services.AddAuthentication(TestAuthHandler.SchemeName).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null);

        // The fallback is registered before the policy it names to prove the order doesn't matter.
        services.AddFallbackAuthorizationPolicy(policy);
        services.AddAuthorizationPoliciesFromSettings(new AuthorizationSettings
        {
            Policies = new() { ["Admin"] = ["admin"] },
        });
    }

    private static void ConfigurePipeline(IApplicationBuilder app)
    {
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
            endpoints.MapGet("/minimal", () => "ok");
            endpoints.MapGet("/minimal-public", () => "ok").AllowAnonymous();
            endpoints.MapHealthChecks("/health");
            endpoints.MapFallback(() => "spa");
        });
    }
}

[ApiController]
[Route(ApiRoutes.BasePath + "/fallback-test")]
public class FallbackTestApiController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();

    [HttpGet("public")]
    [AllowAnonymous]
    public IActionResult GetPublic() => Ok();
}

internal class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";
    public const string UserHeader = "X-Test-User";
    public const string RoleHeader = "X-Test-Role";

    public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(UserHeader, out var user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity(SchemeName);
        identity.AddClaim(new Claim(ClaimTypes.Name, user.ToString()));

        foreach (var role in Request.Headers[RoleHeader])
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, role!));
        }

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
