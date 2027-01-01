using System.Text.Json;
using VoidCore.Finance;
using Xunit;

namespace VoidCore.Test.Finance;

public class InvestmentTests
{
    [Fact]
    public void MediumInvestmentMonthly()
    {
        var request = new InvestmentRequest(10000, 500, 120, 0.08m / 12);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(113669.42m, 60000m, 43669.42m, 10 * 12, response);
        CheckPeriod(500m, 749.47m, 113669.42m, response.Schedule[response.Request.NumberOfPeriods - 1]);
    }

    [Fact]
    public void LargeInitialInvestmentNoContributions()
    {
        var request = new InvestmentRequest(50000, 0, 60, 0.10m / 12);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(82265.45m, 0m, 32265.45m, 5 * 12, response);
        CheckPeriod(0m, 679.88m, 82265.45m, response.Schedule[response.Request.NumberOfPeriods - 1]);
    }

    [Fact]
    public void NoInitialInvestmentPeriodicContributions()
    {
        var request = new InvestmentRequest(0, 1000, 24, 0.06m / 12);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(25431.96m, 24000m, 1431.96m, 2 * 12, response);
        CheckPeriod(1000m, 121.55m, 25431.96m, response.Schedule[response.Request.NumberOfPeriods - 1]);
    }

    [Fact]
    public void ZeroInterestRateInvestment()
    {
        var request = new InvestmentRequest(5000, 200, 36, 0m);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(12200m, 7200m, 0m, 3 * 12, response);
        CheckPeriod(200m, 0m, 12200m, response.Schedule[response.Request.NumberOfPeriods - 1]);
    }

    [Fact]
    public void HighReturnInvestment()
    {
        var request = new InvestmentRequest(1000, 100, 48, 0.15m / 12);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(8338.19m, 4800m, 2538.19m, 4 * 12, response);
        CheckPeriod(100m, 12.50m, 1112.50m, response.Schedule[0]);
        CheckPeriod(100m, 101.71m, 8338.19m, response.Schedule[response.Request.NumberOfPeriods - 1]);
    }

    [Fact]
    public void SmallRegularInvestment()
    {
        var request = new InvestmentRequest(100, 50, 12, 0.04m / 12);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(715.20m, 600m, 15.20m, 1 * 12, response);
        CheckPeriod(50m, 0.33m, 150.33m, response.Schedule[0]);
        CheckPeriod(50m, 2.21m, 715.20m, response.Schedule[response.Request.NumberOfPeriods - 1]);
    }

    [Fact]
    public void LongTermInvestment()
    {
        var request = new InvestmentRequest(25000, 250, 360, 0.07m / 12);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(507905.19m, 90000m, 392905.19m, 30 * 12, response);
        CheckPeriod(250m, 145.83m, 25395.83m, response.Schedule[0]);
        CheckPeriod(250m, 2944.15m, 507905.19m, response.Schedule[response.Request.NumberOfPeriods - 1]);
    }

    [Fact]
    public void NegativeInitialInvestment()
    {
        var request = new InvestmentRequest(-1000, 200, 12, 0.05m / 12);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(1404.61m, 2400m, 4.61m, 1 * 12, response);
        CheckPeriod(200m, -4.17m, -804.17m, response.Schedule[0]);
        CheckPeriod(200m, 5.00m, 1404.61m, response.Schedule[response.Request.NumberOfPeriods - 1]);
    }

    [Fact]
    public void SinglePeriodInvestment()
    {
        var request = new InvestmentRequest(1000, 500, 1, 0.10m);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(1600m, 500m, 100m, 1, response);
        CheckPeriod(500m, 100m, 1600m, response.Schedule[0]);
    }

    [Fact]
    public void RateOfNegativeOneHundredPercentOrLessThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new InvestmentRequest(1000, 100, 12, -1m));
    }

    [Fact]
    public void ArgumentNullExceptionThrownWhenRequestIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => InvestmentCalculator.Calculate(null!));
    }

    [Fact]
    public void RequestWithoutModificationsHasNone()
    {
        var request = new InvestmentRequest(1000, 100, 12, 0.05m / 12);

        Assert.Empty(request.ContributionModifications);
    }

    [Fact]
    public void ContributionModificationAddsToOnePeriod()
    {
        var request = new InvestmentRequest(0, 100, 12, 0m, [new InvestmentContributionModification(6, 500m)]);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(1700m, 1700m, 0m, 12, response);
        CheckPeriod(100m, 0m, 500m, response.Schedule[4]);
        CheckPeriod(600m, 0m, 1100m, response.Schedule[5]);
        CheckPeriod(100m, 0m, 1200m, response.Schedule[6]);
    }

    [Fact]
    public void ContributionModificationEarnsInterestInLaterPeriods()
    {
        var request = new InvestmentRequest(1000, 0, 2, 0.01m, [new InvestmentContributionModification(1, 100m)]);

        var response = InvestmentCalculator.Calculate(request);

        // The contribution is added at the end of the period, so it earns interest from the next period.
        CheckPeriod(100m, 10m, 1110m, response.Schedule[0]);
        CheckPeriod(0m, 11.10m, 1121.10m, response.Schedule[1]);
    }

    [Fact]
    public void ModificationsForTheSamePeriodAreAddedAndOutOfRangeOnesIgnored()
    {
        var request = new InvestmentRequest(0, 100, 12, 0m,
            [
                new InvestmentContributionModification(3, 50m),
                new InvestmentContributionModification(3, 25m),
                new InvestmentContributionModification(0, 1000m),
                new InvestmentContributionModification(13, 1000m),
            ]);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(1275m, 1275m, 0m, 12, response);
        Assert.Equal(175m, response.Schedule[2].Contribution);
    }

    [Fact]
    public void WithdrawalIsLimitedToTheBalance()
    {
        var request = new InvestmentRequest(1000, 0, 3, 0m, [new InvestmentContributionModification(2, -1500m)]);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(0m, -1000m, 0m, 3, response);
        CheckPeriod(0m, 0m, 1000m, response.Schedule[0]);
        CheckPeriod(-1000m, 0m, 0m, response.Schedule[1]);
        CheckPeriod(0m, 0m, 0m, response.Schedule[2]);
    }

    [Fact]
    public void WithdrawalIncludesThePeriodsInterest()
    {
        var request = new InvestmentRequest(1000, 0, 1, 0.01m, [new InvestmentContributionModification(1, -2000m)]);

        var response = InvestmentCalculator.Calculate(request);

        CheckPeriod(-1010m, 10m, 0m, response.Schedule[0]);
    }

    [Fact]
    public void NothingIsWithdrawnFromAnEmptyBalance()
    {
        var request = new InvestmentRequest(0, 0, 2, 0.05m, [new InvestmentContributionModification(2, -100m)]);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(0m, 0m, 0m, 2, response);
        CheckPeriod(0m, 0m, 0m, response.Schedule[1]);
    }

    [Fact]
    public void NothingIsWithdrawnFromANegativeBalance()
    {
        var request = new InvestmentRequest(-1000, 0, 1, 0m, [new InvestmentContributionModification(1, -50m)]);

        var response = InvestmentCalculator.Calculate(request);

        CheckPeriod(0m, 0m, -1000m, response.Schedule[0]);
    }

    [Fact]
    public void NegativePeriodicContributionStopsAtZero()
    {
        var request = new InvestmentRequest(250, -100, 5, 0m);

        var response = InvestmentCalculator.Calculate(request);

        CheckInvestment(0m, -250m, 0m, 5, response);
        CheckPeriod(-100m, 0m, 150m, response.Schedule[0]);
        CheckPeriod(-100m, 0m, 50m, response.Schedule[1]);
        CheckPeriod(-50m, 0m, 0m, response.Schedule[2]);
        CheckPeriod(0m, 0m, 0m, response.Schedule[4]);
    }

    [Fact]
    public void RequestDeserializesFromJsonWithoutModifications()
    {
        var json = """{"InitialInvestment":1000,"PeriodicContribution":100,"NumberOfPeriods":12,"RatePerPeriod":0.01}""";

        var request = JsonSerializer.Deserialize<InvestmentRequest>(json);

        Assert.NotNull(request);
        Assert.Equal(12, request.NumberOfPeriods);
        Assert.Empty(request.ContributionModifications);
    }

    [Fact]
    public void RequestRoundTripsThroughJsonWithModifications()
    {
        var original = new InvestmentRequest(1000, 100, 12, 0.01m, [new InvestmentContributionModification(6, -50m)]);

        var request = JsonSerializer.Deserialize<InvestmentRequest>(JsonSerializer.Serialize(original));

        Assert.NotNull(request);
        var modification = Assert.Single(request.ContributionModifications);
        Assert.Equal(6, modification.PeriodNumber);
        Assert.Equal(-50m, modification.ModificationAmount);
    }

    private static void CheckInvestment(decimal finalValue, decimal totalContributions, decimal totalInterestEarned, int numberOfPeriods, InvestmentResponse investment)
    {
        Assert.Equal(finalValue, decimal.Round(investment.FinalValue, 2));
        Assert.Equal(totalContributions, decimal.Round(investment.TotalContributions, 2));
        Assert.Equal(totalInterestEarned, decimal.Round(investment.TotalInterestEarned, 2));
        Assert.Equal(numberOfPeriods, investment.Request.NumberOfPeriods);
        Assert.Equal(investment.Request.NumberOfPeriods, investment.Schedule.Count);
    }

    private static void CheckPeriod(decimal contribution, decimal interestEarned, decimal periodEndBalance, InvestmentPeriod actual)
    {
        Assert.Equal(contribution, decimal.Round(actual.Contribution, 2));
        Assert.Equal(interestEarned, decimal.Round(actual.InterestEarned, 2));
        Assert.Equal(periodEndBalance, decimal.Round(actual.PeriodEndBalance, 2));
    }
}
