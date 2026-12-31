using System.Diagnostics.CodeAnalysis;
using PizzaOrders.Pricing;

namespace PizzaOrders.Menus;

public sealed record PizzaSize(string Code, string Name, Money Price);

/// <summary>Toppings in a category cost the same share of the pizza's base price.</summary>
public sealed record ToppingCategory(string Code, string Name, BasisPoints Rate);

public sealed record Topping(string Code, string Name, ToppingCategory Category)
{
    public Money PriceOn(PizzaSize size) => size.Price.PercentHalfUp(Category.Rate);
}

/// <summary>Everything that pricing needs to know about what is for sale today.</summary>
public sealed class Menu(
    IReadOnlyList<PizzaSize> sizes,
    IReadOnlyList<ToppingCategory> categories,
    IReadOnlyList<Topping> toppings,
    BasisPoints taxRate)
{
    private readonly Dictionary<string, PizzaSize> _sizes =
        sizes.ToDictionary(size => size.Code, StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, Topping> _toppings =
        toppings.ToDictionary(topping => topping.Code, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<PizzaSize> Sizes => sizes;

    public IReadOnlyList<ToppingCategory> Categories => categories;

    public IReadOnlyList<Topping> Toppings => toppings;

    public BasisPoints TaxRate => taxRate;

    public bool TryGetSize(string code, [NotNullWhen(true)] out PizzaSize? size) =>
        _sizes.TryGetValue(code, out size);

    public bool TryGetTopping(string code, [NotNullWhen(true)] out Topping? topping) =>
        _toppings.TryGetValue(code, out topping);
}
