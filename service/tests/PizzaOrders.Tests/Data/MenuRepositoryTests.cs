using Dapper;
using PizzaOrders.Data;
using PizzaOrders.Pricing;

namespace PizzaOrders.Tests.Data;

public sealed class MenuRepositoryTests : IDisposable
{
    private readonly TestDatabase _test = new();

    private SqliteMenuRepository Menus => new(_test.Database);

    public void Dispose() => _test.Dispose();

    [Fact]
    public void The_seeded_menu_matches_the_spec()
    {
        var menu = Menus.Load();

        Assert.Equal([("Small", 500L), ("Medium", 700L), ("Large", 1200L)],
            menu.Sizes.Select(size => (size.Name, size.Price.Cents)));
        Assert.Equal(["Pepperoni", "Sausage", "Extra cheese", "Onions", "Black olives", "Green peppers"],
            menu.Toppings.Where(topping => topping.Category.Rate == new BasisPoints(800)).Select(topping => topping.Name));
        Assert.Equal(["Bacon", "Chicken", "Garlic", "Artichoke hearts", "Sun-dried tomatoes", "Pineapple"],
            menu.Toppings.Where(topping => topping.Category.Rate == new BasisPoints(1100)).Select(topping => topping.Name));
        Assert.Equal(new BasisPoints(650), menu.TaxRate);
    }

    [Fact]
    public void Promo_codes_are_found_in_any_letter_case()
    {
        Assert.Equal(
            new Promotion("SAVE5", PromoRuleKind.AmountOff, AmountOff: new Money(500), OverSubtotal: new Money(2000)),
            Menus.FindPromo("save5"));
        Assert.Equal(new BasisPoints(1000), Menus.FindPromo("ILOVEPIZZA")?.PercentOff);
        Assert.Null(Menus.FindPromo("NOPE"));
    }

    [Fact]
    public void A_new_size_category_topping_and_promo_are_only_new_rows()
    {
        using (var connection = _test.Database.Open())
            connection.Execute(
                """
                INSERT INTO pizza_sizes VALUES ('GIANT', 'Giant', 2000);
                INSERT INTO topping_categories VALUES ('LUXURY', 'Luxury', 2000);
                INSERT INTO toppings VALUES ('TRUFFLE', 'Truffle', 'LUXURY');
                INSERT INTO promotions VALUES ('HALF', 'PercentOff', 5000, NULL, NULL);
                """);

        var draft = new OrderDraft([new DraftLine("GIANT", 1, ["TRUFFLE"])], Tip.None);
        var promo = new PromoRuleFactory().Create(Menus.FindPromo("HALF")!);
        var price = new PriceCalculator().Calculate(draft, Menus.Load(), promo);

        Assert.Equal(new Money(2400), price.Subtotal); // $20.00 plus 20%
        Assert.Equal(new Money(1200), price.Discount);
    }

    [Fact]
    public void Starting_again_keeps_a_changed_price()
    {
        using (var connection = _test.Database.Open())
            connection.Execute("UPDATE pizza_sizes SET price_cents = 550 WHERE code = 'SMALL'");

        _test.Database.Initialize();

        Assert.Equal(new Money(550), Menus.Load().Sizes[0].Price);
    }
}
