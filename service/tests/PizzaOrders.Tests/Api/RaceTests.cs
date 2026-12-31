using System.Net;

namespace PizzaOrders.Tests.Api;

/// <summary>Sends competing requests at the same moment, many times, against a real database.</summary>
public sealed class RaceTests : IDisposable
{
    private const int Rounds = 40;

    private readonly ServiceUnderTest _service = new();
    private readonly OrderClient _orders;

    public RaceTests() => _orders = new OrderClient(_service.CreateClient());

    public void Dispose() => _service.Dispose();

    [Fact]
    public async Task Cancel_against_kitchen_start_has_exactly_one_winner()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var id = await _orders.SubmitExample();

            var (cancel, start) = await Together(() => _orders.Cancel(id), () => _orders.KitchenMove(id, "Started"));

            Assert.True(cancel.Status == HttpStatusCode.OK ^ start.Status == HttpStatusCode.OK);
            var winner = cancel.Status == HttpStatusCode.OK ? "Cancelled" : "Started";
            Assert.Equal(winner, (await _orders.Get(id)).Body.GetProperty("status").GetString());
        }
    }

    [Fact]
    public async Task Edit_against_kitchen_start_leaves_the_order_that_the_kitchen_saw()
    {
        var smallPizza = Drafts.Of([Drafts.Line("SMALL")]);
        for (var round = 0; round < Rounds; round++)
        {
            var id = await _orders.SubmitExample();

            var (edit, start) = await Together(
                () => _orders.SaveEdit(id, $"edit-{round}", smallPizza, 533),
                () => _orders.KitchenMove(id, "Started"));

            // An edit doesn't stop the kitchen, so the start always works. The edit either got in first or was refused.
            Assert.Equal(HttpStatusCode.OK, start.Status);
            var order = (await _orders.Get(id)).Body;
            Assert.Equal("Started", order.GetProperty("status").GetString());
            Assert.Equal(TotalOf(start.Body), TotalOf(order));
            Assert.Equal(edit.Status == HttpStatusCode.OK ? 533 : 3123, TotalOf(order));
        }
    }

    private static long TotalOf(System.Text.Json.JsonElement order) =>
        order.GetProperty("price").GetProperty("totalCents").GetInt64();

    private static async Task<(Reply First, Reply Second)> Together(Func<Task<Reply>> first, Func<Task<Reply>> second)
    {
        using var gate = new Barrier(2);
        var replies = await Task.WhenAll(new[] { first, second }.Select(send => Task.Run(() =>
        {
            gate.SignalAndWait();
            return send();
        })));
        return (replies[0], replies[1]);
    }
}
