using System.Net.Http.Json;

namespace PizzaOrders.Tests.Api;

/// <summary>The order calls that the tests share.</summary>
internal sealed class OrderClient(HttpClient http)
{
    public Task<Reply> Submit(string key, object draft, long expectedTotalCents) =>
        Send(HttpMethod.Post, "/api/orders", key, new { order = draft, expectedTotalCents });

    public async Task<string> SubmitExample()
    {
        var reply = await Submit(Guid.NewGuid().ToString(), Drafts.Example, 3123);
        return reply.Body.GetProperty("id").GetString()!;
    }

    public Task<Reply> Get(string id) => Send(HttpMethod.Get, $"/api/orders/{id}");

    public Task<Reply> SaveEdit(string id, string key, object draft, long expectedTotalCents) =>
        Send(HttpMethod.Put, $"/api/orders/{id}", key, new { order = draft, expectedTotalCents });

    public Task<Reply> Cancel(string id) => Send(HttpMethod.Post, $"/api/orders/{id}/cancel");

    public Task<Reply> KitchenMove(string id, string status) =>
        Send(HttpMethod.Post, $"/api/kitchen/orders/{id}/status", body: new { status });

    private async Task<Reply> Send(HttpMethod method, string path, string? key = null, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (key is not null)
            request.Headers.Add("Idempotency-Key", key);
        if (body is not null)
            request.Content = JsonContent.Create(body);

        using var response = await http.SendAsync(request);
        return await Reply.From(response);
    }
}
