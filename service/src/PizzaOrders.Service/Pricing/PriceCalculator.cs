using PizzaOrders.Menus;

namespace PizzaOrders.Pricing;

/// <summary>Turns a draft into a price. It has no database or HTTP code, so it can be tested alone.</summary>
public sealed class PriceCalculator
{
    public const int MaxQuantity = 100;
    public const int MaxLines = 50;

    public PriceBreakdown Calculate(OrderDraft draft, Menu menu, IPromoRule promoRule)
    {
        if (draft.Lines.Count == 0)
            throw new InvalidOrderException(OrderPart.Pizzas, "Add at least one pizza to your order.");
        if (draft.Lines.Count > MaxLines)
            throw new InvalidOrderException(OrderPart.Pizzas, $"An order can have up to {MaxLines} different pizzas.");

        var lines = draft.Lines.Select(line => PriceLine(line, menu)).ToList();
        var subtotal = lines.Aggregate(Money.Zero, (sum, line) => sum + line.Total);
        var promo = promoRule.Evaluate(subtotal);
        var discounted = subtotal - promo.Discount;

        return new PriceBreakdown(
            lines,
            subtotal,
            promo,
            menu.TaxRate,
            Tax: discounted.PercentHalfUp(menu.TaxRate),
            Tip: draft.Tip.AmountOn(discounted));
    }

    private static PricedLine PriceLine(DraftLine line, Menu menu)
    {
        if (!menu.TryGetSize(line.SizeCode, out var size))
            throw new InvalidOrderException(OrderPart.Pizzas, $"\"{line.SizeCode}\" is not a pizza size on the menu.");
        if (line.Quantity is < 1 or > MaxQuantity)
            throw new InvalidOrderException(OrderPart.Pizzas, $"The quantity of each pizza must be from 1 to {MaxQuantity}.");

        var toppings = new List<PricedTopping>();
        foreach (var code in line.ToppingCodes)
        {
            if (!menu.TryGetTopping(code, out var topping))
                throw new InvalidOrderException(OrderPart.Pizzas, $"\"{code}\" is not a topping on the menu.");
            if (toppings.Any(added => added.Code == topping.Code))
                throw new InvalidOrderException(OrderPart.Pizzas, $"{topping.Name} can be added once per pizza.");
            toppings.Add(new PricedTopping(topping.Code, topping.Name, topping.PriceOn(size)));
        }

        return new PricedLine(size, line.Quantity, toppings);
    }
}
