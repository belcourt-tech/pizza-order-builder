using PizzaOrders.Pricing;

namespace PizzaOrders.Api;

public sealed record DraftRequest(IReadOnlyList<LineRequest?>? Lines, TipRequest? Tip, string? PromoCode)
{
    public OrderDraft ToDraft() => new(
        [.. (Lines ?? []).Select(line => new DraftLine(
            line?.SizeCode ?? "", line?.Quantity ?? 0, [.. (line?.ToppingCodes ?? []).Select(code => code ?? "")]))],
        Tip is null ? Pricing.Tip.None : Pricing.Tip.Parse(Tip.Kind, Tip.Value),
        PromoCode);
}

public sealed record LineRequest(string? SizeCode, int Quantity, IReadOnlyList<string?>? ToppingCodes);

/// <summary>The value is the text the customer typed, such as "15" or "4.50".</summary>
public sealed record TipRequest(TipKind Kind, string? Value);
