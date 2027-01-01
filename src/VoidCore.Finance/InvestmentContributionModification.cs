namespace VoidCore.Finance;

/// <summary>
/// Represents a change to the contribution for one period of an investment.
/// </summary>
public sealed class InvestmentContributionModification
{
    /// <summary>
    /// Creates a new contribution modification.
    /// </summary>
    /// <param name="periodNumber">The period number where the modification applies.</param>
    /// <param name="modificationAmount">The amount to add to the periodic contribution for the period. A negative amount contributes less,
    /// and a contribution below zero is a withdrawal.</param>
    public InvestmentContributionModification(int periodNumber, decimal modificationAmount)
    {
        PeriodNumber = periodNumber;
        ModificationAmount = modificationAmount;
    }

    /// <summary>
    /// Gets the period number where the modification applies.
    /// </summary>
    public int PeriodNumber { get; }

    /// <summary>
    /// Gets the amount to add to the periodic contribution for the period.
    /// </summary>
    public decimal ModificationAmount { get; }
}
