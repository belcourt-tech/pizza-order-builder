namespace PizzaOrders.Orders;

/// <summary>What the restaurant can do with an order.</summary>
public sealed class KitchenService(IOrderRepository orders, TimeProvider clock)
{
    /// <summary>
    /// Moves an order to the named status. Naming the target, rather than asking for "next", makes a repeated
    /// request harmless: the order is already there.
    /// </summary>
    public Order MoveTo(Guid id, OrderStatus target)
    {
        if (target == OrderStatus.Cancelled)
            throw new MoveRefusedException("Only the customer can cancel an order.");

        var order = orders.Find(id) ?? throw new OrderNotFoundException();
        if (OrderStatusRules.CanMove(order.Status, target)
            && orders.TryMove(id, order.Status, target, clock.GetUtcNow()))
            return orders.Find(id)!;

        // Not an allowed move, or something else changed the order first. Its status now says which.
        order = orders.Find(id)!;
        return order.Status == target
            ? order
            : throw new MoveRefusedException(
                $"This order is {OrderStatusRules.TextFor(order.Status)}, so it can't move to {OrderStatusRules.TextFor(target)}.");
    }
}
