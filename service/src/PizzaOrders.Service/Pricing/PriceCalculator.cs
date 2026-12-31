using PizzaOrders.Menus;

namespace PizzaOrders.Pricing;

/// <summary>Turns a draft into a price. It has no database or HTTP code, so it can be tested alone.</summary>
public sealed class PriceCalculator
{
    public const int MaxQuantity = 100;
    public const int MaxLines = 50;

    public PriceBreakdown Calculate(OrderDraft draft, Menu menu)
    {
        if (draft.Lines.Count == 0)
            throw new InvalidOrderException("Add at least one pizza to your order.");
        if (draft.Lines.Count > MaxLines)
            throw new InvalidOrderException($"An order can have up to {MaxLines} different pizzas.");

        return new PriceBreakdown([.. draft.Lines.Select(line => PriceLine(line, menu))]);
    }

    private static PricedLine PriceLine(DraftLine line, Menu menu)
    {
        if (!menu.TryGetSize(line.SizeCode, out var size))
            throw new InvalidOrderException($"\"{line.SizeCode}\" is not a pizza size on the menu.");
        if (line.Quantity is < 1 or > MaxQuantity)
            throw new InvalidOrderException($"The quantity of each pizza must be from 1 to {MaxQuantity}.");

        var toppings = new List<PricedTopping>();
        foreach (var code in line.ToppingCodes)
        {
            if (!menu.TryGetTopping(code, out var topping))
                throw new InvalidOrderException($"\"{code}\" is not a topping on the menu.");
            if (toppings.Any(added => added.Code == topping.Code))
                throw new InvalidOrderException($"{topping.Name} can be added once per pizza.");
            toppings.Add(new PricedTopping(topping.Code, topping.Name, topping.PriceOn(size)));
        }

        return new PricedLine(size, line.Quantity, toppings);
    }
}
