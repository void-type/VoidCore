using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using System.Net;
using System.Text.Json;
using VoidCore.AspNet.Routing;
using VoidCore.AspNet.Security;
using VoidCore.Test.AspNet.Routing;
using Xunit;

namespace VoidCore.Test.AspNet.Security;

public class AntiforgeryFailureTests
{
    private static async Task<HttpClient> CreateClient()
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Production);

        return await ApiTestHost.CreateClient(
            configureServices: services =>
            {
                services.AddSpaSecurityServices(environment);
                services.AddApiProblemDetails();
            },
            configureBeforeControllers: true);
    }

    [Fact]
    public async Task A_post_without_a_token_is_a_400_that_names_the_antiforgery_token()
    {
        using var client = await CreateClient();

        var response = await client.PostAsync(new Uri("/api/csrf-test/post", UriKind.Relative), new StringContent(string.Empty));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Contains("security token", root.GetProperty("title").GetString(), StringComparison.Ordinal);
        Assert.Contains(SecurityConstants.AntiforgeryTokenHeaderName, root.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(root.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task A_post_with_a_token_that_does_not_match_is_the_same_400()
    {
        using var client = await CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/csrf-test/post", UriKind.Relative));
        request.Headers.Add(SecurityConstants.AntiforgeryTokenHeaderName, "not-a-real-token");

        var response = await client.SendAsync(request);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("security token", json.RootElement.GetProperty("title").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_post_with_the_issued_token_and_cookie_is_accepted()
    {
        using var client = await CreateClient();
        var tokenResponse = await client.GetAsync(new Uri("/api/csrf-test/token", UriKind.Relative));
        using var token = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
        var cookie = tokenResponse.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/csrf-test/post", UriKind.Relative));
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add(SecurityConstants.AntiforgeryTokenHeaderName, token.RootElement.GetProperty("token").GetString());

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_action_that_ignores_the_token_accepts_a_post_without_one()
    {
        using var client = await CreateClient();

        var response = await client.PostAsync(new Uri("/api/csrf-test/ignored", UriKind.Relative), new StringContent(string.Empty));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_get_does_not_need_a_token()
    {
        using var client = await CreateClient();

        var response = await client.GetAsync(new Uri("/api/csrf-test/token", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

[Route(ApiRoutes.BasePath + "/csrf-test")]
public class TestCsrfApiController : ApiControllerBase
{
    [HttpGet("token")]
    public IActionResult GetToken([FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { token = tokens.RequestToken });
    }

    [HttpPost("post")]
    public IActionResult Post() => Ok("posted");

    [IgnoreAntiforgeryToken]
    [HttpPost("ignored")]
    public IActionResult Ignored() => Ok("ignored");
}
