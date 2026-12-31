using PizzaOrders.Pricing;
using static PizzaOrders.Tests.Pricing.TestMenu;

namespace PizzaOrders.Tests.Pricing;

public class PriceCalculatorTests
{
    private static readonly IPromoRule Save5 = new AmountOffRule("SAVE5", new Money(500), new Money(2000));
    private static readonly IPromoRule ILovePizza = new PercentOffRule("ILOVEPIZZA", new BasisPoints(1000));

    private static PriceBreakdown Price(IPromoRule promo, ITip tip, params DraftLine[] lines) =>
        new PriceCalculator().Calculate(new OrderDraft(lines, tip), Standard, promo);

    [Fact]
    public void The_worked_example_from_the_design_adds_up_to_31_23()
    {
        var price = Price(ILovePizza, new PercentTip(new BasisPoints(1500)), Line("LARGE", 2, "PEPPERONI", "BACON"));

        Assert.Equal(new Money(2856), price.Subtotal);
        Assert.Equal(new Money(286), price.Discount);
        Assert.Equal(new Money(167), price.Tax);
        Assert.Equal(new Money(386), price.Tip);
        Assert.Equal(new Money(3123), price.Total);
    }

    [Fact]
    public void A_percentage_tip_is_based_on_the_discounted_price_before_tax()
    {
        var price = Price(ILovePizza, new PercentTip(new BasisPoints(1000)), Line("TWENTY"));

        Assert.Equal(new Money(180), price.Tip); // 10% of $18.00, not of $20.00 or $19.17
    }

    [Fact]
    public void A_dollar_tip_does_not_change_with_the_discount() =>
        Assert.Equal(new Money(450), Price(ILovePizza, new DollarTip(new Money(450)), Line("TWENTY")).Tip);

    [Fact]
    public void Save5_starts_one_cent_over_20_dollars()
    {
        var atTwenty = Price(Save5, Tip.None, Line("TWENTY"));
        var overTwenty = Price(Save5, Tip.None, Line("TWENTY_01"));

        Assert.Equal(new Money(2130), atTwenty.Total);   // 20.00 + 1.30 tax
        Assert.Equal(new Money(1599), overTwenty.Total); // 15.01 + 0.98 tax
    }

    [Fact]
    public void The_total_is_the_sum_of_the_printed_amounts_for_many_orders()
    {
        string[] toppings = ["PEPPERONI", "ONIONS", "BACON"];
        foreach (var size in Standard.Sizes)
            foreach (var promo in new[] { new NoPromo(), Save5, ILovePizza })
                for (var quantity = 1; quantity <= 25; quantity++)
                    for (var count = 0; count <= toppings.Length; count++)
                    {
                        var tip = new PercentTip(new BasisPoints(quantity * 125));
                        var price = Price(promo, tip, Line(size.Code, quantity, toppings[..count]));

                        var line = price.Lines.Single();
                        var unit = line.Size.Price.Cents + line.Toppings.Sum(topping => topping.Price.Cents);
                        Assert.Equal(unit * quantity, price.Subtotal.Cents);
                        Assert.Equal(
                            unit * quantity - price.Discount.Cents + price.Tax.Cents + price.Tip.Cents,
                            price.Total.Cents);
                        Assert.InRange(price.Discount.Cents, 0, price.Subtotal.Cents);
                    }
    }
}
