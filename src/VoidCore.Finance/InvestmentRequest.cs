using System.Text.Json.Serialization;

namespace VoidCore.Finance;

/// <summary>
/// A request to calculate investment growth. Contains the information needed to project investment returns.
/// </summary>
public sealed class InvestmentRequest
{
    /// <summary>
    /// Create a new investment request.
    /// </summary>
    /// <param name="initialInvestment">The initial investment amount.</param>
    /// <param name="periodicContribution">The amount contributed each period.</param>
    /// <param name="numberOfPeriods">The number of investment periods.</param>
    /// <param name="ratePerPeriod">The expected return rate per period.</param>
    /// <exception cref="ArgumentException">Throws when number of periods is less than 1.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Throws when the rate is -100% or lower.</exception>
    public InvestmentRequest(decimal initialInvestment, decimal periodicContribution, int numberOfPeriods, decimal ratePerPeriod)
        : this(initialInvestment, periodicContribution, numberOfPeriods, ratePerPeriod, null)
    {
    }

    /// <summary>
    /// Create a new investment request with changes to the contribution for specific periods.
    /// </summary>
    /// <param name="initialInvestment">The initial investment amount.</param>
    /// <param name="periodicContribution">The amount contributed each period.</param>
    /// <param name="numberOfPeriods">The number of investment periods.</param>
    /// <param name="ratePerPeriod">The expected return rate per period.</param>
    /// <param name="contributionModifications">Changes to the contribution for specific periods. Modifications for the same period are added together,
    /// and modifications for periods outside the investment are ignored.</param>
    /// <exception cref="ArgumentException">Throws when number of periods is less than 1.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Throws when the rate is -100% or lower.</exception>
    public InvestmentRequest(decimal initialInvestment, decimal periodicContribution, int numberOfPeriods, decimal ratePerPeriod,
        IEnumerable<InvestmentContributionModification>? contributionModifications)
    {
        if (numberOfPeriods < 1)
        {
            throw new ArgumentException("Cannot be less than 1.", nameof(numberOfPeriods));
        }

        Financial.EnsureValidRate(ratePerPeriod, nameof(ratePerPeriod));
        InitialInvestment = initialInvestment;
        PeriodicContribution = periodicContribution;
        NumberOfPeriods = numberOfPeriods;
        RatePerPeriod = ratePerPeriod;
        ContributionModifications = contributionModifications?.ToList().AsReadOnly()
            ?? new List<InvestmentContributionModification>().AsReadOnly();
    }

    // System.Text.Json needs one constructor whose parameters match the properties by name and type. Missing modifications deserialize as none.
    [JsonConstructor]
    private InvestmentRequest(decimal initialInvestment, decimal periodicContribution, int numberOfPeriods, decimal ratePerPeriod,
        IReadOnlyList<InvestmentContributionModification>? contributionModifications)
        : this(initialInvestment, periodicContribution, numberOfPeriods, ratePerPeriod, (IEnumerable<InvestmentContributionModification>?)contributionModifications)
    {
    }

    /// <summary>
    /// The initial investment amount.
    /// </summary>
    public decimal InitialInvestment { get; }

    /// <summary>
    /// The amount contributed each period.
    /// </summary>
    public decimal PeriodicContribution { get; }

    /// <summary>
    /// The number of investment periods.
    /// </summary>
    public int NumberOfPeriods { get; }

    /// <summary>
    /// The expected return rate per period.
    /// </summary>
    public decimal RatePerPeriod { get; }

    /// <summary>
    /// Changes to the contribution for specific periods.
    /// </summary>
    public IReadOnlyList<InvestmentContributionModification> ContributionModifications { get; }
}
