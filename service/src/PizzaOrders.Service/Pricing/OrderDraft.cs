namespace PizzaOrders.Pricing;

/// <summary>What the customer asked for, before it has a price.</summary>
public sealed record OrderDraft(IReadOnlyList<DraftLine> Lines, ITip Tip, string? PromoCode = null);

public sealed record DraftLine(string SizeCode, int Quantity, IReadOnlyList<string> ToppingCodes);
