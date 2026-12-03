using VoidCore.Model.Functional;

namespace VoidCore.Model.RuleValidator;

/// <summary>
/// Builds a rule that checks each item of a collection in the request.
/// </summary>
/// <typeparam name="T">The type of request to validate.</typeparam>
/// <typeparam name="TItem">The type of item in the collection.</typeparam>
internal sealed class ForEachRuleBuilder<T, TItem> : IRuleBuilder<TItem>, IRuleSource<T>
{
    private readonly Func<T, IEnumerable<TItem>?> _items;
    private readonly Func<TItem, int, IFailure> _failureBuilder;
    private readonly List<Func<TItem, bool>> _invalidConditions = [];
    private readonly List<Func<TItem, bool>> _suppressConditions = [];

    /// <summary>
    /// Construct a new rule and the underlying failure to give for each item in error.
    /// </summary>
    /// <param name="items">A function that selects the items to check. A null collection has no items.</param>
    /// <param name="failureBuilder">A function that builds a custom IFailure from an item in error and its index.</param>
    internal ForEachRuleBuilder(Func<T, IEnumerable<TItem>?> items, Func<TItem, int, IFailure> failureBuilder)
    {
        _items = items;
        _failureBuilder = failureBuilder;
    }

    /// <inheritdoc/>
    public IRuleBuilder<TItem> ExceptWhen(Func<TItem, bool> suppressCondition)
    {
        _suppressConditions.Add(suppressCondition);
        return this;
    }

    /// <inheritdoc/>
    public IRuleBuilder<TItem> InvalidWhen(Func<TItem, bool> invalidCondition)
    {
        _invalidConditions.Add(invalidCondition);
        return this;
    }

    /// <inheritdoc/>
    IRule<T> IRuleSource<T>.Build()
    {
        return new ForEachRule<T, TItem>(_items, _failureBuilder, _invalidConditions, _suppressConditions);
    }
}
