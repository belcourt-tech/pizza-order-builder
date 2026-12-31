using System.Net;
using Dapper;
using static PizzaOrders.Tests.Api.Drafts;

namespace PizzaOrders.Tests.Api;

public sealed class EditTests : IDisposable
{
    private static readonly object SmallPizza = Of([Line("SMALL", 1, "ONIONS")]);
    private const long SmallPizzaTotal = 575; // 5.40 + 0.35 tax

    private readonly ServiceUnderTest _service = new();
    private readonly OrderClient _orders;

    public EditTests() => _orders = new OrderClient(_service.CreateClient());

    public void Dispose() => _service.Dispose();

    [Fact]
    public async Task An_edit_replaces_the_contents_and_the_price_but_keeps_the_id()
    {
        var id = await _orders.SubmitExample();

        var saved = await _orders.SaveEdit(id, "edit-1", SmallPizza, SmallPizzaTotal);
        var price = (await _orders.Get(id)).Body.GetProperty("price");

        Assert.Equal(HttpStatusCode.OK, saved.Status);
        Assert.Equal(id, saved.Body.GetProperty("id").GetString());
        Assert.Equal("1 small pizza with onions.", price.GetProperty("description").GetString());
        Assert.Equal(SmallPizzaTotal, price.GetProperty("totalCents").GetInt64());
    }

    [Fact]
    public async Task An_edit_after_the_kitchen_starts_is_refused_and_the_original_stands()
    {
        var id = await _orders.SubmitExample();
        await _orders.KitchenMove(id, "Started");

        var reply = await _orders.SaveEdit(id, "edit-1", SmallPizza, SmallPizzaTotal);

        Assert.Equal(HttpStatusCode.Conflict, reply.Status);
        Assert.Equal("order_locked", reply.Code);
        Assert.Contains("your original order stands", reply.Message);
        Assert.Equal(3123, (await _orders.Get(id)).Body.GetProperty("price").GetProperty("totalCents").GetInt64());
    }

    [Fact]
    public async Task A_retried_edit_succeeds_even_if_the_kitchen_has_started_since()
    {
        var id = await _orders.SubmitExample();
        await _orders.SaveEdit(id, "edit-1", SmallPizza, SmallPizzaTotal);
        await _orders.KitchenMove(id, "Started");

        var retry = await _orders.SaveEdit(id, "edit-1", SmallPizza, SmallPizzaTotal);

        Assert.Equal(HttpStatusCode.OK, retry.Status);
        Assert.Equal("Started", retry.Body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Copies_of_an_edit_that_arrive_together_are_saved_once()
    {
        var id = await _orders.SubmitExample();

        var replies = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            Task.Run(() => _orders.SaveEdit(id, "edit-1", SmallPizza, SmallPizzaTotal))));

        Assert.All(replies, reply => Assert.Equal(HttpStatusCode.OK, reply.Status));
        using var connection = _service.Files.Database.Open();
        Assert.Equal(1, connection.ExecuteScalar<long>("SELECT COUNT(*) FROM order_requests WHERE kind = 'Edit'"));
        Assert.Equal(1, connection.ExecuteScalar<long>("SELECT COUNT(*) FROM order_lines"));
    }

    [Fact]
    public async Task An_edit_key_belongs_to_one_order()
    {
        var first = await _orders.SubmitExample();
        var second = await _orders.SubmitExample();
        await _orders.SaveEdit(first, "edit-1", SmallPizza, SmallPizzaTotal);

        var reply = await _orders.SaveEdit(second, "edit-1", SmallPizza, SmallPizzaTotal);

        Assert.Equal("key_reused", reply.Code);
    }

    [Fact]
    public async Task A_cancelled_order_cannot_be_edited()
    {
        var id = await _orders.SubmitExample();
        await _orders.Cancel(id);

        var reply = await _orders.SaveEdit(id, "edit-1", SmallPizza, SmallPizzaTotal);

        Assert.Equal("This order was cancelled, so it can't be changed.", reply.Message);
    }
}
