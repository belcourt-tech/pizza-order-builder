using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PizzaOrders.Orders;
using PizzaOrders.Pricing;

namespace PizzaOrders.Api;

/// <summary>Turns expected refusals into problem responses whose detail can be shown to the customer.</summary>
public sealed class CustomerErrorHandler(OrderDescriber describer) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellation)
    {
        if (ToProblem(exception) is not { } problem)
            return false;

        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(
            problem, options: null, contentType: "application/problem+json", cancellation);
        return true;
    }

    private ProblemDetails? ToProblem(Exception exception) => exception switch
    {
        InvalidOrderException invalid => Problem(400, "invalid_order", invalid.Message, ("part", invalid.Part.ToString())),
        OrderNotFoundException => Problem(404, "order_not_found", exception.Message),
        PriceChangedException changed => Problem(
            409, "price_changed", changed.Message, ("price", PriceResponse.From(changed.Current, describer))),
        RequestKeyReusedException => Problem(409, "key_reused", exception.Message),
        OrderLockedException locked => Problem(
            409, "order_locked", locked.Message, ("order", OrderResponse.From(locked.Order, describer))),
        MoveRefusedException => Problem(409, "move_refused", exception.Message),
        _ => null,
    };

    public static ProblemDetails Problem(
        int status, string code, string message, params (string Name, object? Value)[] extras)
    {
        var problem = new ProblemDetails { Status = status, Detail = message, Extensions = { ["code"] = code } };
        foreach (var (name, value) in extras)
            problem.Extensions[name] = value;
        return problem;
    }
}
