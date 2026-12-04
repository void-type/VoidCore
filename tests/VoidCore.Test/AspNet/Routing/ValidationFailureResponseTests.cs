using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Text.Json;
using VoidCore.AspNet.ClientApp;
using VoidCore.AspNet.Routing;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Files;
using Xunit;

namespace VoidCore.Test.AspNet.Routing;

public class ValidationFailureResponseTests
{
    [Fact]
    public async Task A_failed_result_is_a_400_validation_problem_details_with_the_messages_by_handle()
    {
        using var client = await ApiTestHost.CreateClient();

        var response = await client.GetAsync(new Uri("/api/failure-test/fail", UriKind.Relative));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(root.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrEmpty(root.GetProperty("traceId").GetString()));

        var errors = root.GetProperty("errors");
        Assert.Equal(["Name is required.", "Name is too short."], errors.GetProperty("name").EnumerateArray().Select(x => x.GetString()!).ToArray());
        Assert.Equal(["Something else went wrong."], errors.GetProperty(string.Empty).EnumerateArray().Select(x => x.GetString()!).ToArray());
        Assert.Equal(["groceryItems-3-quantity"], errors.EnumerateObject().Select(x => x.Name).Where(x => x.StartsWith("groceryItems", StringComparison.Ordinal)).ToArray());
    }

    [Fact]
    public async Task The_codes_of_the_failures_are_an_extension()
    {
        using var client = await ApiTestHost.CreateClient();

        var response = await client.GetAsync(new Uri("/api/failure-test/fail", UriKind.Relative));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(["NAME_REQUIRED"], json.RootElement.GetProperty("codes").EnumerateArray().Select(x => x.GetString()!).ToArray());
    }

    [Fact]
    public async Task A_failed_result_without_codes_has_no_codes_extension()
    {
        using var client = await ApiTestHost.CreateClient();

        var response = await client.GetAsync(new Uri("/api/failure-test/fail-without-codes", UriKind.Relative));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.False(json.RootElement.TryGetProperty("codes", out _));
    }

    [Fact]
    public async Task A_failed_typed_result_and_a_failed_file_result_have_the_same_shape()
    {
        using var client = await ApiTestHost.CreateClient();

        foreach (var path in new[] { "/api/failure-test/fail-typed", "/api/failure-test/fail-file", "/api/failure-test/fail-inline-file" })
        {
            var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(["Bad."], json.RootElement.GetProperty("errors").GetProperty("field").EnumerateArray().Select(x => x.GetString()!).ToArray());
        }
    }

    [Fact]
    public async Task Every_failure_is_kept_past_the_default_model_state_limit()
    {
        using var client = await ApiTestHost.CreateClient();

        var response = await client.GetAsync(new Uri("/api/failure-test/fail-many", UriKind.Relative));
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(300, json.RootElement.GetProperty("errors").EnumerateObject().Count());
    }

    [Fact]
    public async Task A_successful_result_is_unchanged()
    {
        using var client = await ApiTestHost.CreateClient();

        var response = await client.GetAsync(new Uri("/api/failure-test/ok", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("fine", await response.Content.ReadAsStringAsync());
    }
}

[Route(ApiRoutes.BasePath + "/failure-test")]
public class TestFailureApiController : ApiControllerBase
{
    [HttpGet("fail")]
    public IActionResult Fail() => HttpResponder.Respond(Result.Fail(
        new Failure("Name is required.", "name", "NAME_REQUIRED"),
        new Failure("Name is too short.", "name"),
        new Failure("Something else went wrong."),
        new Failure("Quantity must be 1 or greater.", "groceryItems-3-quantity")));

    [HttpGet("fail-without-codes")]
    public IActionResult FailWithoutCodes() => HttpResponder.Respond(Result.Fail(new Failure("Bad.", "field")));

    [HttpGet("fail-typed")]
    public IActionResult FailTyped() => HttpResponder.Respond(Result.Fail<string>(new Failure("Bad.", "field")));

    [HttpGet("fail-file")]
    public IActionResult FailFile() => HttpResponder.RespondWithFile(Result.Fail<SimpleFile>(new Failure("Bad.", "field")));

    [HttpGet("fail-inline-file")]
    public IActionResult FailInlineFile() => HttpResponder.RespondWithInlineFile(Result.Fail<SimpleFile>(new Failure("Bad.", "field")));

    [HttpGet("fail-many")]
    public IActionResult FailMany() => HttpResponder.Respond(Result.Fail(
        Enumerable.Range(0, 300).Select(i => (IFailure)new Failure("Bad.", $"field{i}")).ToArray()));

    [HttpGet("ok")]
    public IActionResult Succeed() => HttpResponder.Respond(Result.Ok("fine"));
}
