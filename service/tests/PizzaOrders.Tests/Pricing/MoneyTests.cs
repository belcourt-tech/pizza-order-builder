using PizzaOrders.Pricing;

namespace PizzaOrders.Tests.Pricing;

public class MoneyTests
{
    [Theory]
    [InlineData(100, 50, 1)]     // 0.50 cents rounds up
    [InlineData(100, 49, 0)]     // 0.49 cents rounds down
    [InlineData(2570, 1500, 386)] // 385.5 cents rounds up
    [InlineData(2570, 650, 167)] // 167.05 cents rounds down
    [InlineData(0, 650, 0)]
    public void Percent_rounds_half_a_cent_up(long cents, int rate, long expected) =>
        Assert.Equal(new Money(expected), new Money(cents).PercentHalfUp(new BasisPoints(rate)));

    [Fact]
    public void Text_always_shows_dollars_and_whole_cents()
    {
        Assert.Equal("$20.00", new Money(2000).ToString());
        Assert.Equal("$0.05", new Money(5).ToString());
    }
}
