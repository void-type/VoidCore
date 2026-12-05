using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Reflection;
using System.Text.Json;
using VoidCore.AspNet.Routing;
using Xunit;

namespace VoidCore.Test.AspNet.Routing;

public class ApiControllerBaseTests
{
    [Fact]
    public void The_base_class_applies_ApiController_and_lists_the_problem_responses()
    {
        var type = typeof(ApiControllerBase);

        Assert.NotNull(type.GetCustomAttribute<ApiControllerAttribute>());

        var responses = type.GetCustomAttributes<ProducesResponseTypeAttribute>().ToDictionary(a => a.StatusCode, a => a.Type);

        Assert.Equal(typeof(ValidationProblemDetails), responses[StatusCodes.Status400BadRequest]);
        Assert.Equal(typeof(ProblemDetails), responses[StatusCodes.Status500InternalServerError]);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Exceptions_in_derived_controllers_return_problem_details(string environmentName)
    {
        using var client = await ApiTestHost.CreateClient(environmentName);

        var response = await client.GetAsync(new Uri("/api/base-boom", UriKind.Relative));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Requests_that_cant_be_bound_return_validation_problem_details_for_derived_controllers()
    {
        using var client = await ApiTestHost.CreateClient();

        var response = await client.GetAsync(new Uri("/api/base-echo?page=abc", UriKind.Relative));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("page", out _));
    }
}

[Route(ApiRoutes.BasePath + "/base-boom")]
public class TestBaseBoomApiController : ApiControllerBase
{
    [HttpGet]
    public IActionResult Get() => throw new InvalidOperationException("secret detail");
}

[Route(ApiRoutes.BasePath + "/base-echo")]
public class TestBaseEchoApiController : ApiControllerBase
{
    [HttpGet]
    public IActionResult Get(int page) => Ok(page);
}
