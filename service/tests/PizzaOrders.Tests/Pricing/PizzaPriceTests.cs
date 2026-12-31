using PizzaOrders.Pricing;
using static PizzaOrders.Tests.Pricing.TestMenu;

namespace PizzaOrders.Tests.Pricing;

public class PizzaPriceTests
{
    private static PriceBreakdown Price(params DraftLine[] lines) =>
        new PriceCalculator().Calculate(new OrderDraft(lines, Tip.None), Standard, new NoPromo());

    [Theory]
    [InlineData("SMALL", 500, 40, 55)]
    [InlineData("MEDIUM", 700, 56, 77)]
    [InlineData("LARGE", 1200, 96, 132)]
    public void Toppings_cost_a_share_of_the_size_price(string size, long basePrice, long basic, long premium)
    {
        var line = Price(Line(size, 1, "PEPPERONI", "BACON")).Lines.Single();

        Assert.Equal(new Money(basePrice), line.Size.Price);
        Assert.Equal([new Money(basic), new Money(premium)], line.Toppings.Select(topping => topping.Price));
        Assert.Equal(new Money(basePrice + basic + premium), line.UnitPrice);
    }

    [Fact]
    public void Quantity_multiplies_the_whole_pizza_and_lines_add_up()
    {
        var price = Price(Line("LARGE", 2, "PEPPERONI", "BACON"), Line("SMALL"));

        Assert.Equal(new Money(2856), price.Lines[0].Total);
        Assert.Equal(new Money(3356), price.Subtotal);
    }

    [Fact]
    public void An_order_needs_a_pizza() => AssertRefused("Add at least one pizza");

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void Quantity_must_be_in_range(int quantity) =>
        AssertRefused("from 1 to 100", Line("SMALL", quantity));

    [Fact]
    public void An_order_can_have_up_to_50_lines()
    {
        var fifty = Enumerable.Repeat(Line("SMALL"), 50).ToArray();

        Assert.Equal(new Money(25_000), Price(fifty).Subtotal);
        AssertRefused("up to 50 different pizzas", [.. fifty, Line("SMALL")]);
    }

    [Fact]
    public void Unknown_choices_are_named_in_the_message()
    {
        AssertRefused("\"HUGE\" is not a pizza size", Line("HUGE"));
        AssertRefused("\"GOLD\" is not a topping", Line("SMALL", 1, "GOLD"));
    }

    [Fact]
    public void A_topping_can_be_added_once() =>
        AssertRefused("Onions can be added once", Line("SMALL", 1, "ONIONS", "onions"));

    private static void AssertRefused(string message, params DraftLine[] lines) =>
        Assert.Contains(message, Assert.Throws<InvalidOrderException>(() => Price(lines)).Message);
}
