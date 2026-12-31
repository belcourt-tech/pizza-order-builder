using PizzaOrders.Pricing;

namespace PizzaOrders.Orders;

public enum OrderStatus
{
    NotStarted,
    Started,
    ReadyForPickup,
    Delivered,
    Cancelled,
}

/// <summary>A placed order with the prices it was charged.</summary>
public sealed record Order(
    Guid Id,
    OrderStatus Status,
    PriceBreakdown Price,
    ITip Tip,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public enum OrderRequestKind
{
    Submit,
    Edit,
}

/// <summary>An accepted submission or edit, remembered so that a retry of it can be recognized.</summary>
public sealed record OrderRequest(string Key, Guid OrderId, OrderRequestKind Kind, string BodyHash);
