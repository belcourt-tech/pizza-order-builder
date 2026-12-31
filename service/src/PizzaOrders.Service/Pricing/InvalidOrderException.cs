namespace PizzaOrders.Pricing;

public enum OrderPart
{
    Pizzas,
    Promo,
    Tip,
}

/// <summary>
/// The order can't be accepted as written. The message is shown to the customer, next to the part it is about.
/// </summary>
public sealed class InvalidOrderException(OrderPart part, string message) : Exception(message)
{
    public OrderPart Part => part;
}
