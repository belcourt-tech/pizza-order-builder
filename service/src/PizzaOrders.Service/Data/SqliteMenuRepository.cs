using Dapper;
using PizzaOrders.Menus;
using PizzaOrders.Pricing;

namespace PizzaOrders.Data;

/// <summary>Reads the menu on every call, so a changed row takes effect without a restart.</summary>
public sealed class SqliteMenuRepository(Database database) : IMenuRepository
{
    public Menu Load()
    {
        using var connection = database.Open();

        var sizes = connection
            .Query<(string Code, string Name, long Price)>("SELECT code, name, price_cents FROM pizza_sizes ORDER BY price_cents")
            .Select(row => new PizzaSize(row.Code, row.Name, new Money(row.Price)))
            .ToList();
        var categories = connection
            .Query<(string Code, string Name, int Rate)>("SELECT code, name, rate_bps FROM topping_categories ORDER BY rate_bps")
            .Select(row => new ToppingCategory(row.Code, row.Name, new BasisPoints(row.Rate)))
            .ToList();
        var toppings = connection
            .Query<(string Code, string Name, string Category)>("SELECT code, name, category_code FROM toppings ORDER BY rowid")
            .Select(row => new Topping(row.Code, row.Name, categories.Single(category => category.Code == row.Category)))
            .ToList();
        var taxRate = connection.QuerySingle<int>("SELECT tax_rate_bps FROM pricing_settings");

        return new Menu(sizes, categories, toppings, new BasisPoints(taxRate));
    }

    public Promotion? FindPromo(string code)
    {
        using var connection = database.Open();
        var row = connection.QuerySingleOrDefault<PromotionRow>(
            """
            SELECT code AS Code, rule_kind AS RuleKind, percent_bps AS PercentBps,
                   amount_cents AS AmountCents, over_subtotal_cents AS OverSubtotalCents
            FROM   promotions
            WHERE  code = @code
            """,
            new { code });

        return row is null
            ? null
            : new Promotion(
                row.Code,
                Enum.Parse<PromoRuleKind>(row.RuleKind),
                row.PercentBps is { } percent ? new BasisPoints((int)percent) : null,
                row.AmountCents is { } amount ? new Money(amount) : null,
                row.OverSubtotalCents is { } over ? new Money(over) : null);
    }

    private sealed class PromotionRow
    {
        public required string Code { get; init; }
        public required string RuleKind { get; init; }
        public long? PercentBps { get; init; }
        public long? AmountCents { get; init; }
        public long? OverSubtotalCents { get; init; }
    }
}
