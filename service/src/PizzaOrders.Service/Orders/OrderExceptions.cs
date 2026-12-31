using PizzaOrders.Pricing;

namespace PizzaOrders.Orders;

public sealed class OrderNotFoundException()
    : Exception("We can't find an order with that ID. Check that you copied all of it.");

/// <summary>The customer agreed to a total that is no longer right, so nothing was saved.</summary>
public sealed class PriceChangedException(PriceBreakdown current)
    : Exception($"The total is now {current.Total}. Check it and send your order again.")
{
    public PriceBreakdown Current => current;
}

public sealed class RequestKeyReusedException()
    : Exception("This request key was already used for a different request. Send this one with a new key.");

/// <summary>The kitchen asked for a status that can't follow the current one.</summary>
public sealed class MoveRefusedException(string message) : Exception(message);

/// <summary>The kitchen started the order first, or it is already finished, so the customer can't change it.</summary>
public sealed class OrderLockedException(Order order, string message) : Exception(message)
{
    public Order Order => order;
}
