using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace VoidCore.AspNet.Routing;

/// <summary>
/// Creates the 400 <see cref="ValidationProblemDetails"/> result that API errors share: a request that can't be bound and a domain failure.
/// </summary>
internal static class ValidationProblemResults
{
    internal const string ProblemJson = "application/problem+json";

    /// <summary>
    /// Create the result for the errors in the model state.
    /// </summary>
    /// <param name="httpContext">The current context</param>
    /// <param name="modelState">The errors. The key is the name of the field in error, or empty for an error that isn't about one field.</param>
    /// <param name="codes">Optional error codes to add as the <c>codes</c> extension</param>
    public static ObjectResult Create(HttpContext httpContext, ModelStateDictionary modelState, IReadOnlyCollection<string>? codes = null)
    {
        var problemDetailsFactory = httpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problemDetails = problemDetailsFactory.CreateValidationProblemDetails(httpContext, modelState);

        if (codes is { Count: > 0 })
        {
            problemDetails.Extensions["codes"] = codes;
        }

        // The same result the framework's default factory returns.
        ObjectResult result = problemDetails.Status == StatusCodes.Status400BadRequest
            ? new BadRequestObjectResult(problemDetails)
            : new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };

        result.ContentTypes.Add(ProblemJson);
        result.ContentTypes.Add("application/problem+xml");

        return result;
    }

    /// <summary>
    /// Make the key of a model error match the names the client sends and reads. The leading <c>$.</c> of a JSON path is dropped (the body
    /// itself, <c>$</c>, becomes the empty key); those names are already the JSON names, so they are kept as they are. Any other key is a
    /// member or parameter name, which is converted with the JSON naming policy: with camelCase, <c>Name</c> becomes <c>name</c> and
    /// <c>Items[0].Quantity</c> becomes <c>items[0].quantity</c>. Without a naming policy the names are kept.
    /// </summary>
    /// <param name="key">The model state key</param>
    /// <param name="namingPolicy">The JSON naming policy of the app, or null to keep the names</param>
    public static string NormalizeKey(string key, JsonNamingPolicy? namingPolicy)
    {
        if (key == "$")
        {
            return string.Empty;
        }

        // A path in the JSON body ($.name or $[0].name) already uses the names the client sent.
        if (key.StartsWith("$.", StringComparison.Ordinal))
        {
            return key[2..];
        }

        if (key.StartsWith("$[", StringComparison.Ordinal))
        {
            return key[1..];
        }

        return namingPolicy is null
            ? key
            : string.Join('.', SplitPath(key).Select(segment => ConvertSegment(segment, namingPolicy)));
    }

    // Split on the dots between names, not the ones inside an index like Dict[a.b].
    private static List<string> SplitPath(string key)
    {
        var segments = new List<string>();
        var start = 0;
        var depth = 0;

        for (var i = 0; i < key.Length; i++)
        {
            switch (key[i])
            {
                case '[':
                    depth++;
                    break;
                case ']':
                    depth = Math.Max(0, depth - 1);
                    break;
                case '.' when depth == 0:
                    segments.Add(key[start..i]);
                    start = i + 1;
                    break;
                default:
                    break;
            }
        }

        segments.Add(key[start..]);
        return segments;
    }

    // A segment can end with an index: Items[0].
    private static string ConvertSegment(string segment, JsonNamingPolicy namingPolicy)
    {
        var indexStart = segment.IndexOf('[', StringComparison.Ordinal);

        return indexStart < 0
            ? namingPolicy.ConvertName(segment)
            : namingPolicy.ConvertName(segment[..indexStart]) + segment[indexStart..];
    }
}
