using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;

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
    /// Make the key of a model error match the JSON a client sends and reads: the leading <c>$.</c> of a JSON path is dropped (the body itself,
    /// <c>$</c>, becomes the empty key) and each name in the path starts with a lower-case letter, so <c>Name</c> becomes <c>name</c> and
    /// <c>Items[0].Quantity</c> becomes <c>items[0].quantity</c>.
    /// </summary>
    /// <param name="key">The model state key</param>
    public static string NormalizeKey(string key)
    {
        if (key == "$")
        {
            return string.Empty;
        }

        var path = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;

        return string.Join('.', path.Split('.').Select(LowerFirst));
    }

    private static string LowerFirst(string name)
    {
        return name.Length > 0 && char.IsUpper(name[0])
            ? char.ToLowerInvariant(name[0]) + name[1..]
            : name;
    }
}
