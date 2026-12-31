using System.Net;
using System.Net.Http.Json;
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
}
