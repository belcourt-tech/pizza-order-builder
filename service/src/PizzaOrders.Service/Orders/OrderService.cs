using PizzaOrders.Pricing;

namespace PizzaOrders.Orders;

/// <summary>What the customer can do with an order.</summary>
public sealed class OrderService(IOrderRepository orders, QuoteService quotes, TimeProvider clock)
{
    public Order Get(Guid id) => orders.Find(id) ?? throw new OrderNotFoundException();

    public Order Submit(string key, OrderDraft draft, Money expectedTotal)
    {
        var price = PriceAsAgreed(draft, expectedTotal);
        var now = clock.GetUtcNow();
        var order = new Order(Guid.NewGuid(), OrderStatus.NotStarted, price, draft.Tip, now, now);

        return orders.Add(order, new OrderRequest(key, order.Id, OrderRequestKind.Submit, BodyHash: ""))
            ? order
            : throw new RequestKeyReusedException();
    }

    /// <summary>The customer is only ever charged the total they saw.</summary>
    private PriceBreakdown PriceAsAgreed(OrderDraft draft, Money expectedTotal)
    {
        var price = quotes.Quote(draft);
        return price.Total == expectedTotal ? price : throw new PriceChangedException(price);
    }
}
