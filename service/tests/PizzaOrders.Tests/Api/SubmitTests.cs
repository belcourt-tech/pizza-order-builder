using System.Net;
using System.Net.Http.Json;
using Dapper;
using static PizzaOrders.Tests.Api.Drafts;

namespace PizzaOrders.Tests.Api;

public sealed class SubmitTests : IDisposable
{
    private readonly ServiceUnderTest _service = new();
    private readonly HttpClient _http;
    private readonly OrderClient _orders;

    public SubmitTests()
    {
        _http = _service.CreateClient();
        _orders = new OrderClient(_http);
    }

    public void Dispose() => _service.Dispose();

    [Fact]
    public async Task An_order_is_charged_what_was_quoted_and_can_be_looked_up()
    {
        var quote = await Reply.From(await _http.PostAsJsonAsync("/api/quotes", Example));
        var placed = await _orders.Submit("key-1", Example, quote.Cents("totalCents"));
        var found = await _orders.Get(placed.Body.GetProperty("id").GetString()!);

        Assert.Equal(HttpStatusCode.OK, placed.Status);
        Assert.Equal("Not Started", found.Body.GetProperty("statusText").GetString());
        var charged = found.Body.GetProperty("price");
        Assert.Equal(quote.Cents("totalCents"), charged.GetProperty("totalCents").GetInt64());
        Assert.Equal(quote.Body.GetProperty("description").GetString(), charged.GetProperty("description").GetString());
    }

    [Fact]
    public async Task A_dollar_tip_is_saved_as_dollars()
    {
        var placed = await _orders.Submit("key-1", Of([Line("SMALL")], tipKind: "Dollars", tip: "4.50"), 983);
        var found = await _orders.Get(IdOf(placed)!);

        var tip = found.Body.GetProperty("tip");
        Assert.Equal("Dollars", tip.GetProperty("kind").GetString());
        Assert.Equal("4.50", tip.GetProperty("value").GetString());
        var price = found.Body.GetProperty("price");
        Assert.Equal(450, price.GetProperty("tipCents").GetInt64());
        Assert.Equal(983, price.GetProperty("totalCents").GetInt64()); // 5.00 + 0.33 tax + 4.50 tip
    }

    [Fact]
    public async Task An_out_of_date_total_is_refused_with_the_new_price()
    {
        var reply = await _orders.Submit("key-1", Example, 3000);

        Assert.Equal(HttpStatusCode.Conflict, reply.Status);
        Assert.Equal("price_changed", reply.Code);
        Assert.Equal(3123, reply.Body.GetProperty("price").GetProperty("totalCents").GetInt64());
    }

    [Fact]
    public async Task A_submission_needs_a_request_key()
    {
        var reply = await Reply.From(await _http.PostAsJsonAsync(
            "/api/orders", new { order = Example, expectedTotalCents = 3123 }));

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }

    [Fact]
    public async Task An_unknown_order_is_not_found()
    {
        var reply = await _orders.Get(Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.NotFound, reply.Status);
        Assert.Contains("can't find an order", reply.Message);
    }

    [Fact]
    public async Task The_same_request_sent_again_returns_the_same_order()
    {
        var first = await _orders.Submit("key-1", Example, 3123);
        var retry = await _orders.Submit("key-1", Example, 3123);

        Assert.Equal(HttpStatusCode.OK, retry.Status);
        Assert.Equal(IdOf(first), IdOf(retry));
        Assert.Equal(1, CountOrders());
    }

    [Fact]
    public async Task Copies_that_arrive_together_place_one_order()
    {
        var replies = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => Task.Run(() => _orders.Submit("key-1", Example, 3123))));

        Assert.All(replies, reply => Assert.Equal(HttpStatusCode.OK, reply.Status));
        Assert.Single(replies.Select(IdOf).Distinct());
        Assert.Equal(1, CountOrders());
    }

    [Fact]
    public async Task A_retry_after_a_price_change_still_returns_the_original_order()
    {
        var first = await _orders.Submit("key-1", Example, 3123);
        using (var connection = _service.Files.Database.Open())
            connection.Execute("UPDATE pizza_sizes SET price_cents = 2000 WHERE code = 'LARGE'");

        var retry = await _orders.Submit("key-1", Example, 3123);

        Assert.Equal(IdOf(first), IdOf(retry));
        Assert.Equal(3123, retry.Body.GetProperty("price").GetProperty("totalCents").GetInt64());
    }

    [Fact]
    public async Task The_same_key_with_a_different_order_is_refused()
    {
        await _orders.Submit("key-1", Example, 3123);
        var other = await _orders.Submit("key-1", Of([Line("SMALL")]), 533);

        Assert.Equal(HttpStatusCode.Conflict, other.Status);
        Assert.Equal("key_reused", other.Code);
        Assert.Equal(1, CountOrders());
    }

    [Fact]
    public async Task A_refused_submission_can_use_its_key_again()
    {
        await _orders.Submit("key-1", Example, 3000);
        var corrected = await _orders.Submit("key-1", Example, 3123);

        Assert.Equal(HttpStatusCode.OK, corrected.Status);
    }

    private static string? IdOf(Reply reply) => reply.Body.GetProperty("id").GetString();

    private long CountOrders()
    {
        using var connection = _service.Files.Database.Open();
        return connection.ExecuteScalar<long>("SELECT COUNT(*) FROM orders");
    }
}
