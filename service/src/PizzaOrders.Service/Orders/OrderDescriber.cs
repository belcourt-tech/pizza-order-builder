using PizzaOrders.Pricing;

namespace PizzaOrders.Orders;

/// <summary>Writes an order out in words, one sentence for each line.</summary>
public sealed class OrderDescriber
{
    public string Describe(IEnumerable<PricedLine> lines) => string.Join(" ", lines.Select(Describe));

    private static string Describe(PricedLine line)
    {
        var pizzas = line.Quantity == 1 ? "pizza" : "pizzas";
        var toppings = line.Toppings.Count == 0
            ? "no toppings"
            : Join([.. line.Toppings.Select(topping => topping.Name.ToLowerInvariant())]);

        return $"{line.Quantity} {line.Size.Name.ToLowerInvariant()} {pizzas} with {toppings}.";
    }

    private static string Join(string[] names) => names.Length < 2
        ? names[0]
        : $"{string.Join(", ", names[..^1])} and {names[^1]}";
}
