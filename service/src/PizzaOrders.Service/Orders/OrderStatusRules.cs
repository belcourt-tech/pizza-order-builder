namespace PizzaOrders.Orders;

/// <summary>
/// The allowed moves: Not Started, Started, Ready for Pickup, Delivered, one step at a time.
/// A customer can cancel only while the order is Not Started.
/// </summary>
public static class OrderStatusRules
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Moves = new()
    {
        [OrderStatus.NotStarted] = [OrderStatus.Started, OrderStatus.Cancelled],
        [OrderStatus.Started] = [OrderStatus.ReadyForPickup],
        [OrderStatus.ReadyForPickup] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = [],
    };

    public static bool CanMove(OrderStatus from, OrderStatus to) => Moves[from].Contains(to);

    public static string TextFor(OrderStatus status) => status switch
    {
        OrderStatus.NotStarted => "Not Started",
        OrderStatus.ReadyForPickup => "Ready for Pickup",
        _ => status.ToString(),
    };
}
