namespace PizzaOrders.Pricing;

public enum PromoRuleKind
{
    PercentOff,
    AmountOff,
}

/// <summary>A promo as it is stored. Each rule kind uses only the settings it needs.</summary>
public sealed record Promotion(
    string Code,
    PromoRuleKind RuleKind,
    BasisPoints? PercentOff = null,
    Money? AmountOff = null,
    Money? OverSubtotal = null);

/// <summary>The only place that knows which class handles each rule kind.</summary>
public sealed class PromoRuleFactory
{
    public IPromoRule Create(Promotion promotion) => promotion switch
    {
        { RuleKind: PromoRuleKind.PercentOff, PercentOff: { } percent } =>
            new PercentOffRule(promotion.Code, percent),
        { RuleKind: PromoRuleKind.AmountOff, AmountOff: { } amount } =>
            new AmountOffRule(promotion.Code, amount, promotion.OverSubtotal ?? Money.Zero),
        _ => throw new InvalidOperationException($"Promo {promotion.Code} is missing settings for its rule."),
    };
}
