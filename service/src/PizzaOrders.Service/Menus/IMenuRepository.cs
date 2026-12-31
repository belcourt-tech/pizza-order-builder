using PizzaOrders.Pricing;

namespace PizzaOrders.Menus;

public interface IMenuRepository
{
    Menu Load();

    /// <summary>Finds a promo by its code, in any letter case.</summary>
    Promotion? FindPromo(string code);
}
