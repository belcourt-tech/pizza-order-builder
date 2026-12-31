using Microsoft.AspNetCore.Mvc;
using PizzaOrders.Menus;

namespace PizzaOrders.Api;

[ApiController]
[Route("api/menu")]
public sealed class MenuController(IMenuRepository menus) : ControllerBase
{
    [HttpGet]
    public MenuResponse Get() => MenuResponse.From(menus.Load());
}
