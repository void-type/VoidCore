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

        Assert.Equal([string.Empty], errors.Keys);
        Assert.Equal(["The request body is not valid."], errors[string.Empty]);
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
        Assert.Equal(["id"], errors.Keys);
        Assert.Equal(["The value is not valid."], errors["id"]);
        Assert.DoesNotContain(nameof(TidyRequest), body, StringComparison.Ordinal);
        Assert.DoesNotContain("LineNumber", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Parser_messages_are_kept_in_development_but_the_repeated_body_error_is_still_dropped()
    {
        using var client = await ApiTestHost.CreateClient("Development", _addApiProblemDetails);

        var errors = await PostForErrors(client, """{"id":"x","name":"a"}""");

        Assert.Equal(["id"], errors.Keys);
        Assert.Contains("TidyRequest", errors["id"].Single(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Property_validation_errors_keep_their_messages_and_use_camel_case_keys(string environmentName)
    {
        using var client = await ApiTestHost.CreateClient(environmentName, _addApiProblemDetails);

        var errors = await PostForErrors(client, """{"id":1,"name":null}""");

        Assert.Equal(["name"], errors.Keys);
        Assert.Equal(["The Name field is required."], errors["name"]);
    }

    [Fact]
    public async Task Keys_of_items_in_a_list_use_the_naming_policy()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);

        var response = await client.PostAsync(new Uri("/api/tidy-list", UriKind.Relative), Json("""[{"id":1,"name":null}]"""));
        var errors = ReadErrors(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["[0].name"], errors.Keys);
    }

    [Fact]
    public async Task Member_names_are_kept_when_the_app_has_no_naming_policy()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: services =>
        {
            services.AddApiProblemDetails();
            services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);
        });

        var response = await client.PostAsync(new Uri("/api/tidy-body", UriKind.Relative), Json("""{"id":1,"name":null}"""));
        var errors = ReadErrors(await response.Content.ReadAsStringAsync());

        Assert.Equal(["Name"], errors.Keys);
    }

    [Fact]
    public async Task Member_names_use_the_naming_policy_of_the_app()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: services =>
        {
            services.AddApiProblemDetails();
            services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options => options.JsonSerializerOptions.PropertyNamingPolicy = new UpperNamingPolicy());
        });

        var response = await client.PostAsync(new Uri("/api/tidy-body", UriKind.Relative), Json("""{"ID":1,"NAME":null}"""));
        var errors = ReadErrors(await response.Content.ReadAsStringAsync());

        Assert.Equal(["NAME"], errors.Keys);
    }

    [Fact]
    public async Task Names_in_a_JSON_path_are_kept_as_the_client_sent_them()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);

        var response = await client.PostAsync(new Uri("/api/tidy-body", UriKind.Relative), Json("""{"id":"x","name":"a"}"""));
        var errors = ReadErrors(await response.Content.ReadAsStringAsync());

        Assert.Equal(["id"], errors.Keys);
    }

    [Fact]
    public async Task A_JSON_path_into_a_list_has_no_dollar_prefix()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);

        var response = await client.PostAsync(new Uri("/api/tidy-list", UriKind.Relative), Json("""[{"id":"x","name":"a"}]"""));
        var errors = ReadErrors(await response.Content.ReadAsStringAsync());

        Assert.Equal(["[0].id"], errors.Keys);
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

        Assert.Equal([string.Empty], errors.Keys);
        Assert.Equal(["The request body is not valid."], errors[string.Empty]);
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

    [Fact]
    public async Task A_file_upload_action_gets_requests_that_are_not_multipart()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);

        // Without the setting, the SPA fallback turns each of these into a 404 before the action runs.
        var json = await client.PostAsync(new Uri("/api/tidy-upload", UriKind.Relative), Json("{}"));
        var text = await client.PostAsync(new Uri("/api/tidy-upload", UriKind.Relative), new StringContent("x", Encoding.UTF8, "text/plain"));
        var none = await client.PostAsync(new Uri("/api/tidy-upload", UriKind.Relative), new StringContent(string.Empty));

        foreach (var response in new[] { json, text, none })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("File is required.", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task A_multipart_upload_still_reaches_the_action_with_its_file_and_form_values()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: _addApiProblemDetails);
        using var content = new MultipartFormDataContent
        {
            { new ByteArrayContent([1, 2, 3]), "file", "a.txt" },
            { new StringContent("now"), "timestamp" },
        };

        var response = await client.PostAsync(new Uri("/api/tidy-upload", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("a.txt 3 now", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task An_app_that_post_configures_the_constraint_back_on_gets_the_framework_behavior()
    {
        using var client = await ApiTestHost.CreateClient(configureServices: services =>
        {
            services.AddApiProblemDetails();
            services.PostConfigure<ApiBehaviorOptions>(options => options.SuppressConsumesConstraintForFormFileParameters = false);
        });

        var response = await client.PostAsync(new Uri("/api/tidy-upload", UriKind.Relative), Json("{}"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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

internal sealed class UpperNamingPolicy : System.Text.Json.JsonNamingPolicy
{
    public override string ConvertName(string name) => name.ToUpperInvariant();
}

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

[Route(ApiRoutes.BasePath + "/tidy-upload")]
public class TestTidyUploadApiController : ApiControllerBase
{
    [HttpPost]
    public IActionResult Post(IFormFile? file, [FromForm] string? timestamp)
    {
        return file is null
            ? BadRequest(new { message = "File is required." })
            : Ok($"{file.FileName} {file.Length} {timestamp}");
    }
}
