namespace VoidCore.Model.RuleValidator;

/// <summary>
/// Something that builds a rule when the validator runs, after all conditions have been added.
/// </summary>
/// <typeparam name="T">The type of request to validate.</typeparam>
internal interface IRuleSource<in T>
{
    /// <summary>
    /// Build the rule.
    /// </summary>
    IRule<T> Build();
}
