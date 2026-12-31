using System.Data;
using System.Globalization;
using Dapper;
using PizzaOrders.Menus;
using PizzaOrders.Orders;
using PizzaOrders.Pricing;

namespace PizzaOrders.Data;

public sealed class SqliteOrderRepository(Database database) : IOrderRepository
{
    public Order? Find(Guid id)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction(deferred: true); // one consistent view of all three tables

        var row = connection.QuerySingleOrDefault<OrderRow>(
            """
            SELECT status AS Status, promo_code AS PromoCode, tip_kind AS TipKind, tip_value AS TipValue,
                   subtotal_cents AS Subtotal, discount_cents AS Discount, tax_rate_bps AS TaxRate,
                   tax_cents AS Tax, tip_cents AS Tip, created_at AS CreatedAt, updated_at AS UpdatedAt
            FROM   orders
            WHERE  id = @id
            """,
            new { id = Key(id) }, transaction);
        if (row is null)
            return null;

        var toppings = connection
            .Query<(long LineId, string Code, string Name, long Price)>(
                """
                SELECT line.id, topping.code, topping.name, added.price_cents
                FROM   order_lines line
                JOIN   order_line_toppings added ON added.line_id = line.id
                JOIN   toppings topping ON topping.code = added.topping_code
                WHERE  line.order_id = @id
                ORDER  BY added.rowid
                """,
                new { id = Key(id) }, transaction)
            .ToLookup(topping => topping.LineId, topping => new PricedTopping(topping.Code, topping.Name, new Money(topping.Price)));
        var lines = connection
            .Query<(long Id, string SizeCode, string SizeName, long BasePrice, int Quantity)>(
                """
                SELECT line.id, size.code, size.name, line.base_price_cents, line.quantity
                FROM   order_lines line
                JOIN   pizza_sizes size ON size.code = line.size_code
                WHERE  line.order_id = @id
                ORDER  BY line.position
                """,
                new { id = Key(id) }, transaction)
            .Select(line => new PricedLine(
                new PizzaSize(line.SizeCode, line.SizeName, new Money(line.BasePrice)),
                line.Quantity,
                [.. toppings[line.Id]]))
            .ToList();

        return new Order(
            id,
            Enum.Parse<OrderStatus>(row.Status),
            new PriceBreakdown(
                lines,
                new Money(row.Subtotal),
                new PromoOutcome(row.PromoCode, row.Discount > 0, new Money(row.Discount), null),
                new BasisPoints((int)row.TaxRate),
                new Money(row.Tax),
                new Money(row.Tip)),
            Tip.From(Enum.Parse<TipKind>(row.TipKind), row.TipValue),
            ReadTime(row.CreatedAt),
            ReadTime(row.UpdatedAt));
    }

    public OrderRequest? FindRequest(string key)
    {
        using var connection = database.Open();
        var row = connection.QuerySingleOrDefault<(string OrderId, string Kind, string BodyHash)?>(
            "SELECT order_id, kind, body_hash FROM order_requests WHERE request_key = @key", new { key });

        return row is { } found
            ? new OrderRequest(key, Guid.Parse(found.OrderId), Enum.Parse<OrderRequestKind>(found.Kind), found.BodyHash)
            : null;
    }

    public bool Add(Order order, OrderRequest request)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction(); // takes SQLite's single write lock

        if (IsKeyUsed(transaction, request.Key))
            return false;

        connection.Execute(
            """
            INSERT INTO orders (id, status, promo_code, tip_kind, tip_value, subtotal_cents, discount_cents,
                                tax_rate_bps, tax_cents, tip_cents, total_cents, created_at, updated_at)
            VALUES (@Id, @Status, @PromoCode, @TipKind, @TipValue, @Subtotal, @Discount,
                    @TaxRate, @Tax, @Tip, @Total, @CreatedAt, @UpdatedAt)
            """,
            Columns(order), transaction);
        InsertLines(transaction, order);
        InsertRequest(transaction, request, order.UpdatedAt);

        transaction.Commit();
        return true;
    }

    public EditResult TrySaveEdit(Order order, OrderRequest request)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction(); // takes SQLite's single write lock

        if (IsKeyUsed(transaction, request.Key))
            return EditResult.KeyAlreadyUsed;

        var changed = connection.Execute(
            """
            UPDATE orders
            SET    promo_code = @PromoCode, tip_kind = @TipKind, tip_value = @TipValue,
                   subtotal_cents = @Subtotal, discount_cents = @Discount, tax_rate_bps = @TaxRate,
                   tax_cents = @Tax, tip_cents = @Tip, total_cents = @Total, updated_at = @UpdatedAt
            WHERE  id = @Id AND status = 'NotStarted'
            """,
            Columns(order), transaction);
        if (changed == 0)
            return EditResult.NoLongerNotStarted;

        connection.Execute("DELETE FROM order_lines WHERE order_id = @id", new { id = Key(order.Id) }, transaction);
        InsertLines(transaction, order);
        InsertRequest(transaction, request, order.UpdatedAt);

        transaction.Commit();
        return EditResult.Saved;
    }

    public bool TryMove(Guid id, OrderStatus from, OrderStatus to, DateTimeOffset now)
    {
        using var connection = database.Open();

        // The status check and the change are one statement, so two callers can't both succeed.
        return connection.Execute(
            "UPDATE orders SET status = @to, updated_at = @now WHERE id = @id AND status = @from",
            new { id = Key(id), from = from.ToString(), to = to.ToString(), now = WriteTime(now) }) == 1;
    }

    private static bool IsKeyUsed(IDbTransaction transaction, string key) =>
        transaction.Connection!.ExecuteScalar<bool>(
            "SELECT EXISTS (SELECT 1 FROM order_requests WHERE request_key = @key)", new { key }, transaction);

    private static void InsertRequest(IDbTransaction transaction, OrderRequest request, DateTimeOffset now) =>
        transaction.Connection!.Execute(
            """
            INSERT INTO order_requests (request_key, order_id, kind, body_hash, created_at)
            VALUES (@Key, @OrderId, @Kind, @BodyHash, @CreatedAt)
            """,
            new
            {
                request.Key,
                OrderId = Key(request.OrderId),
                Kind = request.Kind.ToString(),
                request.BodyHash,
                CreatedAt = WriteTime(now),
            },
            transaction);

    private static void InsertLines(IDbTransaction transaction, Order order)
    {
        foreach (var (position, line) in order.Price.Lines.Index())
        {
            var lineId = transaction.Connection!.ExecuteScalar<long>(
                """
                INSERT INTO order_lines (order_id, position, size_code, quantity, base_price_cents, unit_price_cents)
                VALUES (@OrderId, @Position, @SizeCode, @Quantity, @BasePrice, @UnitPrice)
                RETURNING id
                """,
                new
                {
                    OrderId = Key(order.Id),
                    Position = position,
                    SizeCode = line.Size.Code,
                    line.Quantity,
                    BasePrice = line.Size.Price.Cents,
                    UnitPrice = line.UnitPrice.Cents,
                },
                transaction);
            transaction.Connection!.Execute(
                "INSERT INTO order_line_toppings (line_id, topping_code, price_cents) VALUES (@LineId, @Code, @Price)",
                line.Toppings.Select(topping => new { LineId = lineId, topping.Code, Price = topping.Price.Cents }),
                transaction);
        }
    }

    private static object Columns(Order order) => new
    {
        Id = Key(order.Id),
        Status = order.Status.ToString(),
        PromoCode = order.Price.Promo.Code,
        TipKind = order.Tip.Kind.ToString(),
        TipValue = order.Tip.Value,
        Subtotal = order.Price.Subtotal.Cents,
        Discount = order.Price.Discount.Cents,
        TaxRate = order.Price.TaxRate.Value,
        Tax = order.Price.Tax.Cents,
        Tip = order.Price.Tip.Cents,
        Total = order.Price.Total.Cents,
        CreatedAt = WriteTime(order.CreatedAt),
        UpdatedAt = WriteTime(order.UpdatedAt),
    };

    private static string Key(Guid id) => id.ToString("D");

    private static string WriteTime(DateTimeOffset time) =>
        time.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    private static DateTimeOffset ReadTime(string text) =>
        DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private sealed class OrderRow
    {
        public required string Status { get; init; }
        public string? PromoCode { get; init; }
        public required string TipKind { get; init; }
        public long TipValue { get; init; }
        public long Subtotal { get; init; }
        public long Discount { get; init; }
        public long TaxRate { get; init; }
        public long Tax { get; init; }
        public long Tip { get; init; }
        public required string CreatedAt { get; init; }
        public required string UpdatedAt { get; init; }
    }
}
