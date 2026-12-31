using System.Globalization;

namespace PizzaOrders.Pricing;

public enum TipKind
{
    Dollars,
    Percent,
}

/// <summary>Strategy for one way of tipping.</summary>
public interface ITip
{
    TipKind Kind { get; }

    /// <summary>Cents for a dollar tip, basis points for a percentage tip.</summary>
    long Value { get; }

    Money AmountOn(Money discountedSubtotal);
}

public sealed record DollarTip(Money Amount) : ITip
{
    public TipKind Kind => TipKind.Dollars;

    public long Value => Amount.Cents;

    public Money AmountOn(Money discountedSubtotal) => Amount;
}

public sealed record PercentTip(BasisPoints Rate) : ITip
{
    public TipKind Kind => TipKind.Percent;

    public long Value => Rate.Value;

    public Money AmountOn(Money discountedSubtotal) => discountedSubtotal.PercentHalfUp(Rate);
}

public static class Tip
{
    public const int MaxDollars = 1000;
    public const int MaxPercent = 100;

    public static readonly ITip None = new DollarTip(Money.Zero);

    /// <summary>Rebuilds a tip from its stored kind and value.</summary>
    public static ITip From(TipKind kind, long value) => kind switch
    {
        TipKind.Dollars => new DollarTip(new Money(value)),
        TipKind.Percent => new PercentTip(new BasisPoints(checked((int)value))),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown tip kind."),
    };

    /// <summary>Reads what the customer typed, such as "15" or "4.50". Nothing typed means no tip.</summary>
    public static ITip Parse(TipKind kind, string? text)
    {
        text = text?.Trim();
        if (string.IsNullOrEmpty(text))
            return From(kind, 0);

        const NumberStyles style = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
        if (!decimal.TryParse(text, style, CultureInfo.InvariantCulture, out var number))
            throw new InvalidOrderException(OrderPart.Tip, kind == TipKind.Percent
                ? "Enter the tip as a number, such as 15 or 12.5."
                : "Enter the tip in dollars and cents, such as 4 or 4.50.");
        if (number < 0)
            throw new InvalidOrderException(OrderPart.Tip, "A tip can't be less than zero.");
        if (number > (kind == TipKind.Percent ? MaxPercent : MaxDollars))
            throw new InvalidOrderException(OrderPart.Tip, kind == TipKind.Percent
                ? $"A tip can be up to {MaxPercent}% of the order."
                : $"A tip can be up to ${MaxDollars}.");
        if (decimal.Round(number, 2) != number)
            throw new InvalidOrderException(OrderPart.Tip, "Enter the tip with no more than two decimal places.");

        return From(kind, (long)(number * 100));
    }
}
