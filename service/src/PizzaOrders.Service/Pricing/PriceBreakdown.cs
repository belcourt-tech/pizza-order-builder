using PizzaOrders.Menus;

namespace PizzaOrders.Pricing;

public sealed record PricedTopping(string Code, string Name, Money Price);

public sealed record PricedLine(PizzaSize Size, int Quantity, IReadOnlyList<PricedTopping> Toppings)
{
    /// <summary>One pizza: the size price plus each topping, already rounded.</summary>
    public Money UnitPrice => Toppings.Aggregate(Size.Price, (sum, topping) => sum + topping.Price);

    public Money Total => UnitPrice * Quantity;
}

/// <summary>Every amount on the receipt. The total is the sum of amounts that are already rounded.</summary>
public sealed record PriceBreakdown(
    IReadOnlyList<PricedLine> Lines,
    Money Subtotal,
    PromoOutcome Promo,
    BasisPoints TaxRate,
    Money Tax,
    Money Tip)
{
    public Money Discount => Promo.Discount;

    public Money Total => Subtotal - Discount + Tax + Tip;
}
