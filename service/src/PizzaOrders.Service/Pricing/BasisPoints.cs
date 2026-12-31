namespace PizzaOrders.Pricing;

/// <summary>A rate in hundredths of a percent, so 650 is 6.5%.</summary>
public readonly record struct BasisPoints(int Value)
{
    public const int WholeAmount = 10_000;
}
