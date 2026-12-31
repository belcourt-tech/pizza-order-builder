namespace PizzaOrders.Pricing;

/// <summary>The order can't be accepted as written. The message is shown to the customer.</summary>
public sealed class InvalidOrderException(string message) : Exception(message);
