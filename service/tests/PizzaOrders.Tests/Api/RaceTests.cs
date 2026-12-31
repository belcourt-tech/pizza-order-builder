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
