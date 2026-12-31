using PizzaOrders.Orders;

namespace PizzaOrders.Tests.Orders;

public class OrderStatusRulesTests
{
    [Fact]
    public void Only_these_moves_are_allowed()
    {
        var statuses = Enum.GetValues<OrderStatus>();
        var allowed = from start in statuses
                      from end in statuses
                      where OrderStatusRules.CanMove(start, end)
                      select (start, end);

        Assert.Equal(
            [
                (OrderStatus.NotStarted, OrderStatus.Started),
                (OrderStatus.NotStarted, OrderStatus.Cancelled),
                (OrderStatus.Started, OrderStatus.ReadyForPickup),
                (OrderStatus.ReadyForPickup, OrderStatus.Delivered),
            ],
            allowed);
    }
}
