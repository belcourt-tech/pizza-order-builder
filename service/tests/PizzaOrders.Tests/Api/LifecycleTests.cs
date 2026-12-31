using System.Net;

namespace PizzaOrders.Tests.Api;

public sealed class LifecycleTests : IDisposable
{
    private readonly ServiceUnderTest _service = new();
    private readonly OrderClient _orders;

    public LifecycleTests() => _orders = new OrderClient(_service.CreateClient());

    public void Dispose() => _service.Dispose();

    [Fact]
    public async Task The_kitchen_moves_an_order_one_step_at_a_time()
    {
        var id = await _orders.SubmitExample();

        foreach (var status in new[] { "Started", "ReadyForPickup", "Delivered" })
        {
            Assert.Equal(HttpStatusCode.OK, (await _orders.KitchenMove(id, status)).Status);
            Assert.Equal(status, StatusOf(await _orders.Get(id)));
        }
    }

    [Fact]
    public async Task Repeating_a_kitchen_move_changes_nothing()
    {
        var id = await _orders.SubmitExample();

        await _orders.KitchenMove(id, "Started");
        var repeated = await _orders.KitchenMove(id, "Started");

        Assert.Equal(HttpStatusCode.OK, repeated.Status);
        Assert.Equal("Started", StatusOf(repeated));
    }

    [Theory]
    [InlineData("Delivered", "This order is Not Started, so it can't move to Delivered.")]
    [InlineData("Cancelled", "Only the customer can cancel an order.")]
    public async Task The_kitchen_cannot_skip_a_step_or_cancel(string status, string message)
    {
        var id = await _orders.SubmitExample();

        var reply = await _orders.KitchenMove(id, status);

        Assert.Equal(HttpStatusCode.Conflict, reply.Status);
        Assert.Equal(message, reply.Message);
    }

    private static string? StatusOf(Reply reply) => reply.Body.GetProperty("status").GetString();
}
