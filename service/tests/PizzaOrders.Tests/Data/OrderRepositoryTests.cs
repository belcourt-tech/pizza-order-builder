using Dapper;
using Microsoft.Data.Sqlite;
using PizzaOrders.Data;
using PizzaOrders.Orders;
using PizzaOrders.Pricing;

namespace PizzaOrders.Tests.Data;

public sealed class OrderRepositoryTests : IDisposable
{
    private readonly TestDatabase _test = new();

    private SqliteOrderRepository Orders => new(_test.Database);

    public void Dispose() => _test.Dispose();

    [Fact]
    public void A_saved_order_comes_back_the_same()
    {
        var order = NewOrder();
        Orders.Add(order, RequestFor(order));

        var found = Orders.Find(order.Id)!;

        Assert.Equivalent(order, found, strict: true);
        Assert.Equal(order.Price.Total, found.Price.Total);
    }

    [Fact]
    public void A_changed_menu_price_does_not_change_an_old_order()
    {
        var order = NewOrder();
        Orders.Add(order, RequestFor(order));

        using (var connection = _test.Database.Open())
            connection.Execute(
                """
                UPDATE pizza_sizes SET price_cents = 9900;
                UPDATE pricing_settings SET tax_rate_bps = 2000;
                """);

        Assert.Equivalent(order.Price, Orders.Find(order.Id)!.Price, strict: true);
    }

    [Fact]
    public void A_used_request_key_saves_nothing_new()
    {
        var first = NewOrder();
        var second = NewOrder();

        Assert.True(Orders.Add(first, RequestFor(first)));
        Assert.False(Orders.Add(second, RequestFor(second)));

        Assert.Null(Orders.Find(second.Id));
        Assert.Equal(first.Id, Orders.FindRequest("key-1")!.OrderId);
    }

    [Fact]
    public void The_database_refuses_a_total_that_does_not_add_up()
    {
        var order = NewOrder();
        Orders.Add(order, RequestFor(order));

        using var connection = _test.Database.Open();
        Assert.Throws<SqliteException>(() => connection.Execute("UPDATE orders SET total_cents = total_cents + 1"));
    }

    private Order NewOrder()
    {
        var tip = new PercentTip(new BasisPoints(1500));
        var draft = new OrderDraft(
            [new DraftLine("LARGE", 2, ["BACON", "PEPPERONI"]), new DraftLine("SMALL", 1, [])], tip);
        var promo = new PercentOffRule("ILOVEPIZZA", new BasisPoints(1000));
        var price = new PriceCalculator().Calculate(draft, new SqliteMenuRepository(_test.Database).Load(), promo);
        var now = new DateTimeOffset(2026, 12, 31, 18, 30, 0, TimeSpan.Zero);

        return new Order(Guid.NewGuid(), OrderStatus.NotStarted, price, tip, now, now);
    }

    private static OrderRequest RequestFor(Order order) =>
        new("key-1", order.Id, OrderRequestKind.Submit, "hash");
}
