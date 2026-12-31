using Microsoft.AspNetCore.Mvc;
using PizzaOrders.Orders;

namespace PizzaOrders.Api;

[ApiController]
[Route("api/quotes")]
public sealed class QuotesController(QuoteService quotes, OrderDescriber describer) : ControllerBase
{
    /// <summary>Prices a draft without saving anything.</summary>
    [HttpPost]
    public PriceResponse Create(DraftRequest request) =>
        PriceResponse.From(quotes.Quote(request.ToDraft()), describer);
}
