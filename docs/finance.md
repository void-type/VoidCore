# VoidCore.Finance

[![NuGet package](https://img.shields.io/nuget/v/VoidCore.Finance.svg)](https://www.nuget.org/packages/VoidCore.Finance/)

## Installation

```powerShell
dotnet add package VoidCore.Finance
```

## Features

VoidCore.Finance is a financial library with primary focus on simple amortization and time-value of money.

It started as a replacement for the Visual Basic and Excel Financial functions for C#. It includes a basic amortization calculator for performance-optimized schedule creation.

[Payment Calculator](https://github.com/void-type/PaymentCalculator) is an example app that uses VoidCore.Finance.

## Changing payments and contributions

Both calculators take changes for specific periods:

* `AmortizationRequest` takes `AmortizationPaymentModification`s that add to or reduce the payment. A payment smaller than the interest due adds the unpaid interest to the balance (`InterestCapitalized`).
* `InvestmentRequest` takes `InvestmentContributionModification`s that add to or reduce the contribution. A contribution below zero is a withdrawal. A withdrawal can't take the balance below zero: it is limited to what the balance holds, and nothing is withdrawn from a balance that is already zero or less.

```csharp
// Contribute 500 a month, with an extra 2,000 in the 12th month.
// In the 60th month, -5,500 cancels that month's 500 and withdraws 5,000.
var request = new InvestmentRequest(10000, 500, 120, 0.06m / 12,
    [
        new InvestmentContributionModification(12, 2000),
        new InvestmentContributionModification(60, -5500),
    ]);

var response = InvestmentCalculator.Calculate(request);
```

Changes for the same period are added together, and changes for periods outside the schedule are ignored.
