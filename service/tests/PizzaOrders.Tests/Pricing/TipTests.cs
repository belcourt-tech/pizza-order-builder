using PizzaOrders.Pricing;

namespace PizzaOrders.Tests.Pricing;

public class TipTests
{
    [Theory]
    [InlineData(TipKind.Dollars, "4.50", 450)]
    [InlineData(TipKind.Dollars, " 4 ", 400)]
    [InlineData(TipKind.Percent, "15", 386)]
    [InlineData(TipKind.Percent, "12.5", 321)]
    [InlineData(TipKind.Percent, "", 0)]
    [InlineData(TipKind.Dollars, null, 0)]
    public void Both_ways_of_tipping_give_whole_cents(TipKind kind, string? text, long cents) =>
        Assert.Equal(new Money(cents), Tip.Parse(kind, text).AmountOn(new Money(2570)));

    [Theory]
    [InlineData(TipKind.Percent, "lots", "Enter the tip as a number")]
    [InlineData(TipKind.Dollars, "$4", "Enter the tip in dollars and cents")]
    [InlineData(TipKind.Dollars, "-1", "can't be less than zero")]
    [InlineData(TipKind.Dollars, "4.505", "no more than two decimal places")]
    [InlineData(TipKind.Percent, "101", "up to 100%")]
    [InlineData(TipKind.Dollars, "1000.01", "up to $1000")]
    public void Bad_input_gets_a_clear_message(TipKind kind, string text, string message) =>
        Assert.Contains(message, Assert.Throws<InvalidOrderException>(() => Tip.Parse(kind, text)).Message);

    [Fact]
    public void A_stored_tip_comes_back_the_same()
    {
        var tip = Tip.Parse(TipKind.Percent, "12.5");
        Assert.Equal(tip, Tip.From(tip.Kind, tip.Value));
    }
}
