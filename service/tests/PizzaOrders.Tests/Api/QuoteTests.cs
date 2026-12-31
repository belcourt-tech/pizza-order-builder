using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using static PizzaOrders.Tests.Api.Drafts;

namespace PizzaOrders.Tests.Api;

public sealed class QuoteTests : IDisposable
{
    private readonly ServiceUnderTest _service = new();
    private readonly HttpClient _client;

    public QuoteTests() => _client = _service.CreateClient();

    public void Dispose() => _service.Dispose();

    private async Task<Reply> Quote(object draft) => await Reply.From(await _client.PostAsJsonAsync("/api/quotes", draft));

    [Fact]
    public async Task The_menu_gives_each_topping_a_price_for_each_size()
    {
        var menu = await _client.GetFromJsonAsync<JsonElement>("/api/menu");

        var bacon = menu.GetProperty("categories")[1].GetProperty("toppings")[0];
        Assert.Equal("Bacon", bacon.GetProperty("name").GetString());
        Assert.Equal(132, bacon.GetProperty("priceCentsBySize").GetProperty("LARGE").GetInt64());
    }

    [Fact]
    public async Task A_quote_has_every_amount_and_a_description()
    {
        var quote = await Quote(Example);

        Assert.Equal(2856, quote.Cents("subtotalCents"));
        Assert.Equal(286, quote.Cents("discountCents"));
        Assert.Equal(167, quote.Cents("taxCents"));
        Assert.Equal(386, quote.Cents("tipCents"));
        Assert.Equal(3123, quote.Cents("totalCents"));
        Assert.Equal("2 large pizzas with pepperoni and bacon.", quote.Body.GetProperty("description").GetString());
    }

    [Fact]
    public async Task The_description_covers_every_line()
    {
        var quote = await Quote(Of([Line("SMALL"), Line("MEDIUM", 3, "ONIONS", "GARLIC", "BACON"), Line("LARGE", 1, "BACON")]));

        Assert.Equal(
            "1 small pizza with no toppings. 3 medium pizzas with onions, garlic and bacon. 1 large pizza with bacon.",
            quote.Body.GetProperty("description").GetString());
    }

    [Fact]
    public async Task Save5_goes_off_with_a_reason_and_comes_back_by_itself()
    {
        var below = await Quote(Of([Line("LARGE")], promo: "SAVE5"));
        var above = await Quote(Of([Line("LARGE", 2)], promo: "SAVE5"));

        var paused = below.Body.GetProperty("promo");
        Assert.False(paused.GetProperty("isActive").GetBoolean());
        Assert.Equal("SAVE5 needs an order over $20.00 before tax.", paused.GetProperty("message").GetString());
        Assert.Equal(0, below.Cents("discountCents"));
        Assert.Equal(500, above.Cents("discountCents"));
    }

    [Fact]
    public async Task Refusals_name_the_part_of_the_order_and_the_reason()
    {
        await AssertRefused(Of([]), "Pizzas", "Add at least one pizza");
        await AssertRefused(Of([Line("LARGE")], promo: "FREE"), "Promo", "\"FREE\"");
        await AssertRefused(Of([Line("LARGE")], tip: "abc"), "Tip", "as a number");
        await AssertRefused(new { lines = new object?[] { null } }, "Pizzas", "is not a pizza size");
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"lines":[{"sizeCode":"SMALL","quantity":1.5}]}""")]
    [InlineData("""{"tip":{"kind":"Coins","value":"1"}}""")]
    public async Task A_request_that_cannot_be_read_gets_a_plain_message(string body)
    {
        var reply = await Reply.From(await _client.PostAsync(
            "/api/quotes", new StringContent(body, Encoding.UTF8, "application/json")));

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
        Assert.Equal("unreadable_request", reply.Code);
    }

    private async Task AssertRefused(object draft, string part, string message)
    {
        var reply = await Quote(draft);
        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
        Assert.Equal(part, reply.Body.GetProperty("part").GetString());
        Assert.Contains(message, reply.Message);
    }
}
