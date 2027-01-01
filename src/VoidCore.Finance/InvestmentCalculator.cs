namespace VoidCore.Finance;

/// <summary>
/// Calculates an investment growth schedule with information about periodic contributions and returns.
/// </summary>
public static class InvestmentCalculator
{
    /// <summary>
    /// Calculate the investment growth. Each period earns interest on its beginning balance, then adds its contribution: the periodic contribution
    /// plus any contribution modifications for the period. A contribution below zero is a withdrawal, which can't take the balance below zero:
    /// it is limited to what the balance holds, and nothing is withdrawn from a balance that is already zero or less.
    /// </summary>
    /// <param name="request">The request to calculate</param>
    /// <returns>A completed InvestmentResponse</returns>
    /// <exception cref="ArgumentNullException">Throws when request is null.</exception>
    public static InvestmentResponse Calculate(InvestmentRequest request)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request), "Calculator request cannot be null.");
        }

        var ratePerPeriod = request.RatePerPeriod;
        var numberOfPeriods = request.NumberOfPeriods;
        var initialInvestment = request.InitialInvestment;
        var periodicContribution = request.PeriodicContribution;

        var modificationsByPeriod = request.ContributionModifications
            .GroupBy(modification => modification.PeriodNumber)
            .ToDictionary(group => group.Key, group => group.Sum(modification => modification.ModificationAmount));

        var schedule = new InvestmentPeriod[numberOfPeriods];
        var beginningBalance = initialInvestment;

        for (var periodNumber = 1; periodNumber <= numberOfPeriods; periodNumber++)
        {
            var interestEarned = beginningBalance * ratePerPeriod;

            modificationsByPeriod.TryGetValue(periodNumber, out var modificationAmount);

            var contribution = LimitWithdrawal(periodicContribution + modificationAmount, beginningBalance + interestEarned);

            var periodEndBalance = beginningBalance + interestEarned + contribution;

            schedule[periodNumber - 1] = new InvestmentPeriod(periodNumber, contribution, interestEarned, periodEndBalance);

            beginningBalance = periodEndBalance;
        }

        var finalValue = schedule.LastOrDefault()?.PeriodEndBalance ?? initialInvestment;
        // What was actually contributed, after any withdrawals were limited to the balance.
        var totalContributions = schedule.Sum(p => p.Contribution);
        var totalInterestEarned = schedule.Sum(p => p.InterestEarned);

        return new InvestmentResponse(finalValue, totalContributions, totalInterestEarned, schedule, request);
    }

    /// <summary>
    /// A withdrawal (a contribution below zero) can take out at most what the balance holds.
    /// </summary>
    private static decimal LimitWithdrawal(decimal contribution, decimal balanceBeforeContribution)
    {
        if (contribution >= 0)
        {
            return contribution;
        }

        return Math.Max(contribution, -Math.Max(0, balanceBeforeContribution));
    }
}
