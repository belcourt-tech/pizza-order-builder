using PizzaOrders.Pricing;

namespace PizzaOrders.Orders;

/// <summary>What the customer can do with an order.</summary>
public sealed class OrderService(IOrderRepository orders, QuoteService quotes, TimeProvider clock)
{
    public Order Get(Guid id) => orders.Find(id) ?? throw new OrderNotFoundException();

    /// <summary>Places an order once, however many times the same request arrives.</summary>
    public Order Submit(string key, OrderDraft draft, Money expectedTotal)
    {
        var now = clock.GetUtcNow();
        var request = new OrderRequest(
            key, Guid.NewGuid(), OrderRequestKind.Submit, RequestFingerprint.Of(draft, expectedTotal));

        // Before pricing, so a retry still finds its order after a price change.
        if (FindEarlierResult(request) is { } earlier)
            return earlier;

        var price = PriceAsAgreed(draft, expectedTotal);
        var order = new Order(request.OrderId, OrderStatus.NotStarted, price, draft.Tip, now, now);

        // A copy of this request can still be saved first. The key is then taken, and that copy's order is the answer.
        return orders.Add(order, request) ? order : FindEarlierResult(request)!;
    }

    /// <summary>Cancels an order that the kitchen hasn't started. Cancelling it again is not an error.</summary>
    public Order Cancel(Guid id)
    {
        orders.TryMove(id, OrderStatus.NotStarted, OrderStatus.Cancelled, clock.GetUtcNow());

        var order = Get(id);
        return order.Status == OrderStatus.Cancelled
            ? order
            : throw new OrderLockedException(order, "The kitchen has started this order, so it can't be cancelled.");
    }

    private Order? FindEarlierResult(OrderRequest request)
    {
        if (orders.FindRequest(request.Key) is not { } earlier)
            return null;

        return earlier.Kind == request.Kind && earlier.BodyHash == request.BodyHash
            ? Get(earlier.OrderId)
            : throw new RequestKeyReusedException();
    }

    /// <summary>The customer is only ever charged the total they saw.</summary>
    private PriceBreakdown PriceAsAgreed(OrderDraft draft, Money expectedTotal)
    {
        var price = quotes.Quote(draft);
        return price.Total == expectedTotal ? price : throw new PriceChangedException(price);
    }
}
