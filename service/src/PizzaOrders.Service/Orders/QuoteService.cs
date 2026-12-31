using PizzaOrders.Menus;
using PizzaOrders.Pricing;

namespace PizzaOrders.Orders;

/// <summary>Prices a draft with today's menu. The running total and the final charge both come from here.</summary>
public sealed class QuoteService(IMenuRepository menus, PromoRuleFactory promoRules, PriceCalculator calculator)
{
    public PriceBreakdown Quote(OrderDraft draft) => calculator.Calculate(draft, menus.Load(), FindRule(draft.PromoCode));

    private IPromoRule FindRule(string? code)
    {
        code = code?.Trim();
        if (string.IsNullOrEmpty(code))
            return new NoPromo();

        var promotion = menus.FindPromo(code) ?? throw new InvalidOrderException(
            OrderPart.Promo, $"We don't recognize the promo code \"{code}\". Check the spelling and try again.");
        return promoRules.Create(promotion);
    }
}
