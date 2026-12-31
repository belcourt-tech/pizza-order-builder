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

    /// <summary>
    /// Replaces an order that the kitchen hasn't started, at today's menu prices. If the kitchen starts it first,
    /// the original order stands.
    /// </summary>
    public Order SaveEdit(Guid id, string key, OrderDraft draft, Money expectedTotal)
    {
        var request = new OrderRequest(key, id, OrderRequestKind.Edit, RequestFingerprint.Of(draft, expectedTotal));
        if (FindEarlierResult(request) is { } earlier)
            return earlier;

        var original = Get(id);
        if (original.Status != OrderStatus.NotStarted)
            throw EditTooLate(original);

        var edited = original with
        {
            Price = PriceAsAgreed(draft, expectedTotal),
            Tip = draft.Tip,
            UpdatedAt = clock.GetUtcNow(),
        };
        return orders.TrySaveEdit(edited, request) switch
        {
            EditResult.Saved => edited,
            EditResult.KeyAlreadyUsed => FindEarlierResult(request)!,
            _ => throw EditTooLate(Get(id)),
        };
    }

    private static OrderLockedException EditTooLate(Order order) => new(order, order.Status == OrderStatus.Cancelled
        ? "This order was cancelled, so it can't be changed."
        : "The kitchen started this order before your changes were saved, so your original order stands.");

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

        var isRetry = earlier.Kind == request.Kind
            && earlier.BodyHash == request.BodyHash
            && (request.Kind == OrderRequestKind.Submit || earlier.OrderId == request.OrderId);
        return isRetry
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
