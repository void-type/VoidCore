using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;
using System.Text.Json;
using VoidCore.AspNet.Routing;
using Xunit;

namespace VoidCore.Test.AspNet.Routing;

public class ApiProblemDetailsTests
{
    private static readonly Action<IServiceCollection> _addApiProblemDetails = services => services.AddApiProblemDetails();

    [Fact]
    public async Task Invalid_json_reports_only_the_body_in_production()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);

        var errors = await PostForErrors(client, "{bad");

        Assert.Equal(["$"], errors.Keys);
        Assert.Equal(["The request body is not valid."], errors["$"]);
    }

    [Fact]
    public async Task Wrong_typed_values_hide_the_parser_message_in_production()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);

        var response = await client.PostAsync(new Uri("/api/tidy-body", UriKind.Relative), Json("""{"id":"x","name":"a"}"""));
        var body = await response.Content.ReadAsStringAsync();
        var errors = ReadErrors(body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(["$.id"], errors.Keys);
        Assert.Equal(["The value is not valid."], errors["$.id"]);
        Assert.DoesNotContain(nameof(TidyRequest), body, StringComparison.Ordinal);
        Assert.DoesNotContain("LineNumber", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Parser_messages_are_kept_in_development_but_the_repeated_body_error_is_still_dropped()
    {
        using var client = await ApiTestHost.CreateClient("Development", _addApiProblemDetails);

        var errors = await PostForErrors(client, """{"id":"x","name":"a"}""");

        Assert.Equal(["$.id"], errors.Keys);
        Assert.Contains("TidyRequest", errors["$.id"].Single(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Property_validation_errors_are_unchanged(string environmentName)
    {
        using var client = await ApiTestHost.CreateClient(environmentName, _addApiProblemDetails);

        var errors = await PostForErrors(client, """{"id":1,"name":null}""");

        Assert.Equal(["Name"], errors.Keys);
        Assert.Equal(["The Name field is required."], errors["Name"]);
    }

    [Fact]
    public async Task An_empty_body_keeps_its_own_message_and_drops_the_repeated_body_error()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);

        var errors = await PostForErrors(client, string.Empty);

        Assert.Equal([string.Empty], errors.Keys);
        Assert.Equal(["A non-empty request body is required."], errors[string.Empty]);
    }

    [Fact]
    public async Task Query_binding_errors_are_unchanged()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);

        var response = await client.GetAsync(new Uri("/api/base-echo?page=abc", UriKind.Relative));
        var errors = ReadErrors(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["page"], errors.Keys);
        Assert.Equal(["The value 'abc' is not valid."], errors["page"]);
    }

    [Fact]
    public async Task An_app_that_post_configures_its_own_response_factory_after_it_wins()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: services =>
        {
            services.AddApiProblemDetails();
            services.PostConfigure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = _ => new ObjectResult("custom") { StatusCode = StatusCodes.Status418ImATeapot });
        });

        var response = await client.PostAsync(new Uri("/api/tidy-body", UriKind.Relative), Json("{bad"));

        Assert.Equal((HttpStatusCode)StatusCodes.Status418ImATeapot, response.StatusCode);
    }

    [Fact]
    public async Task It_works_when_called_before_AddControllers()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails, configureBeforeControllers: true);

        var errors = await PostForErrors(client, "{bad");

        Assert.Equal(["$"], errors.Keys);
        Assert.Equal(["The request body is not valid."], errors["$"]);
    }

    [Fact]
    public async Task Every_error_is_kept_up_to_the_configured_maximum()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: services =>
        {
            services.AddApiProblemDetails();
            services.Configure<MvcOptions>(options => options.MaxModelValidationErrors = 1000);
        });

        // Every item has a null name, so each one is a validation error.
        var items = string.Join(",", Enumerable.Range(0, 300).Select(i => $$"""{"id":{{i}},"name":null}"""));
        var response = await client.PostAsync(new Uri("/api/tidy-list", UriKind.Relative), Json($"[{items}]"));
        var errors = ReadErrors(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(300, errors.Count);
    }

    [Fact]
    public async Task It_registers_problem_details_and_passes_the_configuration_along()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: services =>
        {
            services.AddApiProblemDetails(options => options.CustomizeProblemDetails = context => context.ProblemDetails.Extensions["app"] = "tested");
            services.AddApiProblemDetails();
        });

        var response = await client.GetAsync(new Uri("/api/base-boom", UriKind.Relative));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("tested", json.RootElement.GetProperty("app").GetString());
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private static async Task<Dictionary<string, string[]>> PostForErrors(HttpClient client, string json)
    {
        var response = await client.PostAsync(new Uri("/api/tidy-body", UriKind.Relative), Json(json));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        return ReadErrors(await response.Content.ReadAsStringAsync());
    }

    private static Dictionary<string, string[]> ReadErrors(string body)
    {
        using var json = JsonDocument.Parse(body);

        return json.RootElement.GetProperty("errors")
            .EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(e => e.GetString()!).ToArray());
    }
}

public record TidyRequest(int Id, string Name);

[Route(ApiRoutes.BasePath + "/tidy-body")]
public class TestTidyBodyApiController : ApiControllerBase
{
    [HttpPost]
    public IActionResult Post(TidyRequest request) => Ok(request);
}

[Route(ApiRoutes.BasePath + "/tidy-list")]
public class TestTidyListApiController : ApiControllerBase
{
    [HttpPost]
    public IActionResult Post(List<TidyRequest> requests) => Ok(requests);
}
