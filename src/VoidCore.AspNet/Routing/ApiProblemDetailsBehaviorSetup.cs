using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace VoidCore.AspNet.Routing;

/// <summary>
/// Replaces the response for a request that can't be bound with a tidier <see cref="ValidationProblemDetails"/>. It runs after every
/// other configuration of <see cref="ApiBehaviorOptions"/>, because MVC assigns its own default factory when MVC is added, and that
/// can happen after <c>AddApiProblemDetails</c> is called.
/// </summary>
internal sealed class ApiProblemDetailsBehaviorSetup : IPostConfigureOptions<ApiBehaviorOptions>
{
    internal const string BodyNotValid = "The request body is not valid.";
    internal const string ValueNotValid = "The value is not valid.";

    // What the framework shows for an error that has an exception and no message.
    private const string InputNotValid = "The input was not valid.";

    private readonly bool _includeParserMessages;

    public ApiProblemDetailsBehaviorSetup(IHostEnvironment environment)
    {
        _includeParserMessages = environment.IsDevelopment();
    }

    public void PostConfigure(string? name, ApiBehaviorOptions options)
    {
        options.InvalidModelStateResponseFactory = CreateResponse;

        // An IFormFile parameter makes ApiController require multipart/form-data. Normally another content type gets a 415, but the SPA
        // fallback that UseSpaEndpoints maps has no content type constraint, so the framework skips the 415 and the request gets a 404
        // before the action runs. Let those requests reach the action so it can report the missing file itself.
        options.SuppressConsumesConstraintForFormFileParameters = true;
    }

    private ObjectResult CreateResponse(ActionContext context)
    {
        var modelState = Tidy(context);
        var problemDetailsFactory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problemDetails = problemDetailsFactory.CreateValidationProblemDetails(context.HttpContext, modelState);

        // The same result the framework's default factory returns.
        ObjectResult result = problemDetails.Status == StatusCodes.Status400BadRequest
            ? new BadRequestObjectResult(problemDetails)
            : new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };

        result.ContentTypes.Add("application/problem+json");
        result.ContentTypes.Add("application/problem+xml");

        return result;
    }

    private ModelStateDictionary Tidy(ActionContext context)
    {
        var bodyParameterNames = context.ActionDescriptor.Parameters
            .Where(parameter => parameter.BindingInfo?.BindingSource == BindingSource.Body)
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var entries = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToList();

        // A body that can't be read also fails the "required" check of the body parameter itself, which only repeats the real error.
        var dropBodyParameterErrors = entries.Exists(entry => !bodyParameterNames.Contains(entry.Key));

        // Keep the limit the request's model state was created with, or errors past the default of 200 would be dropped.
        var tidy = new ModelStateDictionary(context.ModelState.MaxAllowedErrors);

        foreach (var (key, entry) in entries)
        {
            if (dropBodyParameterErrors && bodyParameterNames.Contains(key))
            {
                continue;
            }

            foreach (var error in entry!.Errors)
            {
                tidy.AddModelError(key, GetMessage(key, error));
            }
        }

        return tidy;
    }

    private string GetMessage(string key, ModelError error)
    {
        // Keys under "$" are paths in the JSON body. Their messages come from the JSON parser and name internal types.
        if (!_includeParserMessages && key.StartsWith('$'))
        {
            return key.Length == 1 ? BodyNotValid : ValueNotValid;
        }

        return string.IsNullOrEmpty(error.ErrorMessage) ? InputNotValid : error.ErrorMessage;
    }
}
