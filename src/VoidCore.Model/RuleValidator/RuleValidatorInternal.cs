using VoidCore.Model.Events;
using VoidCore.Model.Functional;
using VoidCore.Model.Guards;

namespace VoidCore.Model.RuleValidator;

/// <summary>
/// Internal logic for a custom rule-based request validator.
/// </summary>
/// <typeparam name="T">The type of entities to validate</typeparam>
public sealed class RuleValidatorInternal<T> : IRequestValidator<T>
{
    private readonly List<IRuleSource<T>> _ruleSources = [];

    internal RuleValidatorInternal()
    {
    }

    /// <inheritdoc/>
    public IResult<T> Validate(T request)
    {
        return _ruleSources
            .Select(source => source.Build().Run(request))
            .Combine()
            .Select(() => request);
    }

    /// <summary>
    /// Create a new rule for this request.
    /// </summary>
    /// <param name="failureBuilder">A builder function for the failure to give upon invalid request.</param>
    /// <returns>A rule builder to continue building this rule</returns>
    public IRuleBuilder<T> CreateRule(Func<T, IFailure> failureBuilder)
    {
        var rule = new RuleBuilder<T>(failureBuilder);
        _ruleSources.Add(rule);
        return rule;
    }

    /// <summary>
    /// Create a new rule for this request.
    /// </summary>
    /// <param name="failure">The failure to give upon invalid request.</param>
    /// <returns>A rule builder to continue building this rule</returns>
    public IRuleBuilder<T> CreateRule(IFailure failure)
    {
        return CreateRule(_ => failure);
    }

    /// <summary>
    /// Create a new rule for this request.
    /// </summary>
    /// <param name="errorMessage">UI friendly error message</param>
    /// <param name="uiHandle">The entity property name that is in error. Can be mapped to a field on the view</param>
    /// <returns>A rule builder to continue building this rule</returns>
    public IRuleBuilder<T> CreateRule(string errorMessage, string? uiHandle = null)
    {
        return CreateRule(_ => new Failure(errorMessage, uiHandle));
    }

    /// <summary>
    /// Create a new rule that checks each item of a collection in this request. The rule fails once for every item that is in
    /// error, so a UI can mark every item in error instead of only the first. The returned rule builder works on an item, so
    /// <c>InvalidWhen</c> and <c>ExceptWhen</c> take an item and the extensions like <c>InvalidWhenNullOrWhiteSpace</c> select from an item.
    /// </summary>
    /// <typeparam name="TItem">The type of item in the collection</typeparam>
    /// <param name="items">Selects the collection to check. A null collection has no items and passes.</param>
    /// <param name="failureBuilder">A builder function for the failure to give for an item in error and its index in the collection.</param>
    /// <returns>A rule builder for an item to continue building this rule</returns>
    public IRuleBuilder<TItem> CreateRuleForEach<TItem>(Func<T, IEnumerable<TItem>?> items, Func<TItem, int, IFailure> failureBuilder)
    {
        items.EnsureNotNull();
        failureBuilder.EnsureNotNull();

        var rule = new ForEachRuleBuilder<T, TItem>(items, failureBuilder);
        _ruleSources.Add(rule);
        return rule;
    }

    /// <summary>
    /// Create a new rule that checks each item of a collection in this request. The rule fails once for every item that is in
    /// error, so a UI can mark every item in error instead of only the first. The returned rule builder works on an item, so
    /// <c>InvalidWhen</c> and <c>ExceptWhen</c> take an item and the extensions like <c>InvalidWhenNullOrWhiteSpace</c> select from an item.
    /// </summary>
    /// <typeparam name="TItem">The type of item in the collection</typeparam>
    /// <param name="items">Selects the collection to check. A null collection has no items and passes.</param>
    /// <param name="failureBuilder">A builder function for the failure to give for an item in error.</param>
    /// <returns>A rule builder for an item to continue building this rule</returns>
    public IRuleBuilder<TItem> CreateRuleForEach<TItem>(Func<T, IEnumerable<TItem>?> items, Func<TItem, IFailure> failureBuilder)
    {
        failureBuilder.EnsureNotNull();

        return CreateRuleForEach(items, (item, _) => failureBuilder(item));
    }
}
