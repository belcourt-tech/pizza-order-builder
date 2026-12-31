using PizzaOrders.Menus;
using PizzaOrders.Pricing;

namespace PizzaOrders.Tests.Pricing;

internal static class TestMenu
{
    private static readonly ToppingCategory Basic = new("BASIC", "Basic", new BasisPoints(800));
    private static readonly ToppingCategory Premium = new("PREMIUM", "Premium", new BasisPoints(1100));

    public static readonly Menu Standard = new(
        [
            new("SMALL", "Small", new Money(500)),
            new("MEDIUM", "Medium", new Money(700)),
            new("LARGE", "Large", new Money(1200)),
            new("TWENTY", "Twenty dollars", new Money(2000)),
            new("TWENTY_01", "A cent more", new Money(2001)),
        ],
        [Basic, Premium],
        [
            new("PEPPERONI", "Pepperoni", Basic),
            new("ONIONS", "Onions", Basic),
            new("BACON", "Bacon", Premium),
        ],
        new BasisPoints(650));

    public static DraftLine Line(string size, int quantity = 1, params string[] toppings) =>
        new(size, quantity, toppings);
}
