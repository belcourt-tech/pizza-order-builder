using System.Security.Cryptography;
using System.Text.Json;
using PizzaOrders.Pricing;

namespace PizzaOrders.Orders;

/// <summary>A hash of what a request asks for, used to tell a retry from a different request with the same key.</summary>
public static class RequestFingerprint
{
    public static string Of(OrderDraft draft, Money expectedTotal) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            draft.Lines,
            draft.Tip.Kind,
            draft.Tip.Value,
            PromoCode = draft.PromoCode?.Trim().ToUpperInvariant() ?? "",
            expectedTotal.Cents,
        })));
}
