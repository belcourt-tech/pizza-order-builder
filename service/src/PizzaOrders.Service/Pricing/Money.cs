using System.Globalization;

namespace PizzaOrders.Pricing;

/// <summary>An amount in whole US cents. Every rounded charge goes through <see cref="PercentHalfUp"/>.</summary>
public readonly record struct Money(long Cents) : IComparable<Money>
{
    public static readonly Money Zero = new(0);

    public static Money operator +(Money left, Money right) => new(checked(left.Cents + right.Cents));

    public static Money operator -(Money left, Money right) => new(checked(left.Cents - right.Cents));

    public static Money operator *(Money amount, int times) => new(checked(amount.Cents * times));

    public static bool operator >(Money left, Money right) => left.Cents > right.Cents;

    public static bool operator <(Money left, Money right) => left.Cents < right.Cents;

    public static Money Min(Money left, Money right) => left < right ? left : right;

    /// <summary>A share of this amount, with half a cent rounded up. Amounts are never negative here.</summary>
    public Money PercentHalfUp(BasisPoints rate) =>
        new(checked(Cents * rate.Value + BasisPoints.WholeAmount / 2) / BasisPoints.WholeAmount);

    public int CompareTo(Money other) => Cents.CompareTo(other.Cents);

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"${Cents / 100m:0.00}");
}
