using Microsoft.AspNetCore.Mvc;
using PizzaOrders.Orders;

namespace PizzaOrders.Api;

/// <summary>The restaurant's side. It has no sign-in because the exercise rules out authentication.</summary>
[ApiController]
[Route("api/kitchen/orders")]
public sealed class KitchenController(KitchenService kitchen, OrderDescriber describer) : ControllerBase
{
    /// <summary>Moves an order to Started, ReadyForPickup or Delivered.</summary>
    [HttpPost("{id:guid}/status")]
    public OrderResponse MoveTo(Guid id, MoveOrderRequest request) =>
        OrderResponse.From(kitchen.MoveTo(id, request.Status), describer);
}

public sealed record MoveOrderRequest(OrderStatus Status);
