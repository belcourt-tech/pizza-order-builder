using PizzaOrders.Pricing;

namespace PizzaOrders.Tests.Pricing;

public class PromoRuleTests
{
    private static readonly PromoRuleFactory Factory = new();

    private static readonly IPromoRule Save5 = Factory.Create(new Promotion(
        "SAVE5", PromoRuleKind.AmountOff, AmountOff: new Money(500), OverSubtotal: new Money(2000)));

    private static readonly IPromoRule ILovePizza = Factory.Create(new Promotion(
        "ILOVEPIZZA", PromoRuleKind.PercentOff, PercentOff: new BasisPoints(1000)));

    [Fact]
    public void Save5_is_off_at_exactly_20_dollars_and_says_why()
    {
        var outcome = Save5.Evaluate(new Money(2000));

        Assert.False(outcome.IsActive);
        Assert.Equal(Money.Zero, outcome.Discount);
        Assert.Equal("SAVE5 needs an order over $20.00 before tax.", outcome.Message);
    }

    [Fact]
    public void Save5_takes_5_dollars_off_from_20_01()
    {
        var outcome = Save5.Evaluate(new Money(2001));

        Assert.True(outcome.IsActive);
        Assert.Equal(new Money(500), outcome.Discount);
    }

    [Fact]
    public void ILovePizza_takes_10_percent_off_any_order() =>
        Assert.Equal(new Money(286), ILovePizza.Evaluate(new Money(2856)).Discount);

    [Fact]
    public void A_fixed_discount_never_exceeds_the_order() =>
        Assert.Equal(new Money(300), new AmountOffRule("FIVE", new Money(500), Money.Zero)
            .Evaluate(new Money(300)).Discount);

    [Fact]
    public void A_promo_without_its_settings_is_refused() =>
        Assert.Throws<InvalidOperationException>(() =>
            Factory.Create(new Promotion("BROKEN", PromoRuleKind.PercentOff)));
}
