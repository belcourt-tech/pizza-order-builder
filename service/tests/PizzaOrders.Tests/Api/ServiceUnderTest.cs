using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PizzaOrders.Tests.Data;

namespace PizzaOrders.Tests.Api;

/// <summary>The real service over HTTP, with its own database file.</summary>
public sealed class ServiceUnderTest : WebApplicationFactory<Program>
{
    public TestDatabase Files { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Orders", Files.ConnectionString);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            Files.Dispose();
    }
}

/// <summary>A response body that has already been read.</summary>
public sealed record Reply(HttpStatusCode Status, JsonElement Body)
{
    public string? Message => Body.GetProperty("detail").GetString();

    public string? Code => Body.GetProperty("code").GetString();

    public long Cents(string name) => Body.GetProperty(name).GetInt64();

    public static async Task<Reply> From(HttpResponseMessage response) =>
        new(response.StatusCode, await response.Content.ReadFromJsonAsync<JsonElement>());
}

internal static class Drafts
{
    public static object Line(string size, int quantity = 1, params string[] toppings) =>
        new { sizeCode = size, quantity, toppingCodes = toppings };

    public static object Of(object[] lines, string? promo = null, string tipKind = "Percent", string tip = "") =>
        new { lines, promoCode = promo, tip = new { kind = tipKind, value = tip } };

    /// <summary>The worked example from the design, which comes to $31.23.</summary>
    public static readonly object Example =
        Of([Line("LARGE", 2, "PEPPERONI", "BACON")], promo: "ilovepizza", tip: "15");
}
