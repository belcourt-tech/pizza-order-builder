namespace PizzaOrders.Orders;

public interface IOrderRepository
{
    Order? Find(Guid id);

    OrderRequest? FindRequest(string key);

    /// <summary>Saves a new order with its request key. Returns false if the key is already used.</summary>
    bool Add(Order order, OrderRequest request);
}
