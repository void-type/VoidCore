using VoidCore.Model.Functional;

namespace VoidCore.Model.RuleValidator;

/// <summary>
/// A rule that checks each item of a collection in the request and fails once for every item in error.
/// </summary>
/// <typeparam name="T">The type of request to validate.</typeparam>
/// <typeparam name="TItem">The type of item in the collection.</typeparam>
internal sealed class ForEachRule<T, TItem> : IRule<T>
{
    private readonly Func<T, IEnumerable<TItem>?> _items;
    private readonly Func<TItem, int, IFailure> _failureBuilder;
    private readonly IReadOnlyList<Func<TItem, bool>> _invalidConditions;
    private readonly IReadOnlyList<Func<TItem, bool>> _suppressConditions;

    internal ForEachRule(
        Func<T, IEnumerable<TItem>?> items,
        Func<TItem, int, IFailure> failureBuilder,
        IReadOnlyList<Func<TItem, bool>> invalidConditions,
        IReadOnlyList<Func<TItem, bool>> suppressConditions)
    {
        _items = items;
        _failureBuilder = failureBuilder;
        _invalidConditions = invalidConditions;
        _suppressConditions = suppressConditions;
    }

    /// <inheritdoc/>
    public IResult Run(T request)
    {
        var items = _items(request);

        if (items is null)
        {
            return Result.Ok();
        }

        // The rule runs each item synchronously, so the failure builder sees the index of the item being checked.
        var index = 0;
        var itemRule = new Rule<TItem>(item => _failureBuilder(item, index), _invalidConditions, _suppressConditions);
        var results = new List<IResult>();

        foreach (var item in items)
        {
            results.Add(itemRule.Run(item));
            index++;
        }

        return Result.Combine(results);
    }
}
