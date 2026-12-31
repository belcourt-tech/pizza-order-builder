namespace PizzaOrders.Orders;

public interface IOrderRepository
{
    Order? Find(Guid id);

    OrderRequest? FindRequest(string key);

    /// <summary>Saves a new order with its request key. Returns false if the key is already used.</summary>
    bool Add(Order order, OrderRequest request);

    /// <summary>Changes the status only if it is still <paramref name="from"/>. Returns false if it is not.</summary>
    bool TryMove(Guid id, OrderStatus from, OrderStatus to, DateTimeOffset now);
}
