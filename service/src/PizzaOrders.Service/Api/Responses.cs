using PizzaOrders.Menus;
using PizzaOrders.Orders;
using PizzaOrders.Pricing;

namespace PizzaOrders.Api;

/// <summary>What is for sale, with every price worked out so that no client has to.</summary>
public sealed record MenuResponse(IReadOnlyList<SizeResponse> Sizes, IReadOnlyList<CategoryResponse> Categories)
{
    public static MenuResponse From(Menu menu) => new(
        [.. menu.Sizes.Select(size => new SizeResponse(size.Code, size.Name, size.Price.Cents))],
        [.. menu.Categories.Select(category => new CategoryResponse(
            category.Code,
            category.Name,
            [.. menu.Toppings.Where(topping => topping.Category == category).Select(topping => new ToppingResponse(
                topping.Code,
                topping.Name,
                menu.Sizes.ToDictionary(size => size.Code, size => topping.PriceOn(size).Cents)))]))]);
}

public sealed record SizeResponse(string Code, string Name, long PriceCents);

public sealed record CategoryResponse(string Code, string Name, IReadOnlyList<ToppingResponse> Toppings);

public sealed record ToppingResponse(string Code, string Name, IReadOnlyDictionary<string, long> PriceCentsBySize);

/// <summary>The receipt, as shown while building an order and after placing it.</summary>
public sealed record PriceResponse(
    IReadOnlyList<LineResponse> Lines,
    long SubtotalCents,
    PromoResponse? Promo,
    long DiscountCents,
    decimal TaxRatePercent,
    long TaxCents,
    long TipCents,
    long TotalCents,
    string Description)
{
    public static PriceResponse From(PriceBreakdown price, OrderDescriber describer) => new(
        [.. price.Lines.Select(line => new LineResponse(
            line.Size.Code,
            line.Size.Name,
            line.Quantity,
            [.. line.Toppings.Select(topping => new LineToppingResponse(topping.Code, topping.Name, topping.Price.Cents))],
            line.UnitPrice.Cents,
            line.Total.Cents))],
        price.Subtotal.Cents,
        price.Promo.Code is { } code ? new PromoResponse(code, price.Promo.IsActive, price.Promo.Message) : null,
        price.Discount.Cents,
        price.TaxRate.Value / 100m,
        price.Tax.Cents,
        price.Tip.Cents,
        price.Total.Cents,
        describer.Describe(price.Lines));
}

public sealed record LineResponse(
    string SizeCode,
    string SizeName,
    int Quantity,
    IReadOnlyList<LineToppingResponse> Toppings,
    long UnitPriceCents,
    long TotalCents);

public sealed record LineToppingResponse(string Code, string Name, long PriceCents);

/// <summary>An inactive promo stays on the order, and the message says what it needs.</summary>
public sealed record PromoResponse(string Code, bool IsActive, string? Message);
