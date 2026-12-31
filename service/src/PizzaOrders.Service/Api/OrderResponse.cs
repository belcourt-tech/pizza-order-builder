using System.Globalization;
using PizzaOrders.Orders;
using PizzaOrders.Pricing;

namespace PizzaOrders.Api;

public sealed record OrderResponse(
    Guid Id,
    OrderStatus Status,
    string StatusText,
    PriceResponse Price,
    TipRequest Tip,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static OrderResponse From(Order order, OrderDescriber describer) => new(
        order.Id,
        order.Status,
        TextFor(order.Status),
        PriceResponse.From(order.Price, describer),
        new TipRequest(order.Tip.Kind, (order.Tip.Value / 100m).ToString("0.00", CultureInfo.InvariantCulture)),
        order.CreatedAt,
        order.UpdatedAt);

    private static string TextFor(OrderStatus status) => status switch
    {
        OrderStatus.NotStarted => "Not Started",
        OrderStatus.ReadyForPickup => "Ready for Pickup",
        _ => status.ToString(),
    };
}
