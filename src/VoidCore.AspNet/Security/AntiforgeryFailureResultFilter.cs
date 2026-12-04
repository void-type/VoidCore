using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using VoidCore.AspNet.Routing;

namespace VoidCore.AspNet.Security;

/// <summary>
/// Gives a request that failed antiforgery validation a 400 <see cref="ProblemDetails"/> that says so. Without it the framework's empty
/// 400 becomes a generic "Bad Request", which looks like any other bad request and hides that the token or its cookie is missing.
/// </summary>
internal sealed class AntiforgeryFailureResultFilter : IAlwaysRunResultFilter, IOrderedFilter
{
    internal const string Title = "The security token for this request is missing or invalid.";

    internal static readonly string Detail =
        $"Send the antiforgery token in the {SecurityConstants.AntiforgeryTokenHeaderName} header, together with the antiforgery cookie it was issued with. " +
        "If the page has been open for a long time, reload it to get a new token.";

    // Run before the filter ApiController adds, which turns an empty 400 into a generic ProblemDetails.
    public int Order => int.MinValue;

    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not IAntiforgeryValidationFailedResult)
        {
            return;
        }

        var problemDetailsFactory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problemDetails = problemDetailsFactory.CreateProblemDetails(
            context.HttpContext,
            StatusCodes.Status400BadRequest,
            title: Title,
            detail: Detail);

        var result = new ObjectResult(problemDetails) { StatusCode = StatusCodes.Status400BadRequest };
        result.ContentTypes.Add(ValidationProblemResults.ProblemJson);
        result.ContentTypes.Add("application/problem+xml");

        context.Result = result;
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
