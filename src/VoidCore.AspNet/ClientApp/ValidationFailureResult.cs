using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VoidCore.AspNet.Routing;
using VoidCore.Model.Functional;

namespace VoidCore.AspNet.ClientApp;

/// <summary>
/// The 400 response for domain failures: a <see cref="ValidationProblemDetails"/> whose <c>errors</c> map each failure's UI handle (the
/// name of the field in error) to its messages. A failure without a handle is under the empty key. Failure codes, if any, are in the
/// <c>codes</c> extension.
/// </summary>
internal sealed class ValidationFailureResult : IActionResult
{
    private readonly IReadOnlyCollection<IFailure> _failures;

    public ValidationFailureResult(IReadOnlyCollection<IFailure> failures)
    {
        _failures = failures;
    }

    public Task ExecuteResultAsync(ActionContext context)
    {
        // Don't let the model state's default limit of errors drop failures.
        var modelState = new ModelStateDictionary(int.MaxValue);

        foreach (var failure in _failures)
        {
            modelState.AddModelError(failure.UiHandle ?? string.Empty, failure.Message);
        }

        var codes = _failures
            .Select(failure => failure.Code)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return ValidationProblemResults.Create(context.HttpContext, modelState, codes).ExecuteResultAsync(context);
    }
}
