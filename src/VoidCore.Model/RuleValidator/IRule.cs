using VoidCore.Model.Functional;

namespace VoidCore.Model.RuleValidator;

/// <summary>
/// A built rule that can validate a request.
/// </summary>
/// <typeparam name="T">The type of request to validate.</typeparam>
internal interface IRule<in T>
{
    /// <summary>
    /// Run this rule to validate the request.
    /// </summary>
    /// <param name="request">The request to validate</param>
    IResult Run(T request);
}
