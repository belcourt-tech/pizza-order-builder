namespace PizzaOrders.Pricing;

/// <summary>What a promo does to one order. An inactive promo says why in its message.</summary>
public sealed record PromoOutcome(string? Code, bool IsActive, Money Discount, string? Message);

/// <summary>Strategy for one promo. A promo with its own conditions is a new class.</summary>
public interface IPromoRule
{
    PromoOutcome Evaluate(Money subtotal);
}

/// <summary>Null object, so an order without a code is priced the same way as one with a code.</summary>
public sealed class NoPromo : IPromoRule
{
    public PromoOutcome Evaluate(Money subtotal) => new(null, false, Money.Zero, null);
}

public sealed class PercentOffRule(string code, BasisPoints percentOff) : IPromoRule
{
    public PromoOutcome Evaluate(Money subtotal) => new(code, true, subtotal.PercentHalfUp(percentOff), null);
}

/// <summary>A fixed amount off an order that is strictly over a subtotal.</summary>
public sealed class AmountOffRule(string code, Money amountOff, Money overSubtotal) : IPromoRule
{
    public PromoOutcome Evaluate(Money subtotal) =>
        subtotal > overSubtotal
            ? new(code, true, Money.Min(amountOff, subtotal), null)
            : new(code, false, Money.Zero, $"{code} needs an order over {overSubtotal} before tax.");
}
