using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PizzaOrders.Orders;
using PizzaOrders.Pricing;

namespace PizzaOrders.Api;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(OrderService orders, OrderDescriber describer) : ControllerBase
{
    public const string KeyHeader = "Idempotency-Key";

    [HttpGet("{id:guid}")]
    public OrderResponse Get(Guid id) => OrderResponse.From(orders.Get(id), describer);

    /// <summary>Places an order. The expected total is the one the customer saw in the last quote.</summary>
    [HttpPost]
    public OrderResponse Submit(
        [FromHeader(Name = KeyHeader), Required, StringLength(100)] string key, SaveOrderRequest request) =>
        OrderResponse.From(
            orders.Submit(key, request.Order.ToDraft(), new Money(request.ExpectedTotalCents)), describer);

    /// <summary>Saves changes to an order that the kitchen hasn't started.</summary>
    [HttpPut("{id:guid}")]
    public OrderResponse SaveEdit(
        Guid id, [FromHeader(Name = KeyHeader), Required, StringLength(100)] string key, SaveOrderRequest request) =>
        OrderResponse.From(
            orders.SaveEdit(id, key, request.Order.ToDraft(), new Money(request.ExpectedTotalCents)), describer);

    [HttpPost("{id:guid}/cancel")]
    public OrderResponse Cancel(Guid id) => OrderResponse.From(orders.Cancel(id), describer);
}

public sealed record SaveOrderRequest(DraftRequest Order, long ExpectedTotalCents);
