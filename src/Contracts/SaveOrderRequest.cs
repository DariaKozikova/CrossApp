namespace CrossApp.Contracts;

public sealed record SaveOrderLineRequest(
    string ProductId,
    string Name,
    decimal Price,
    int Quantity);

public sealed record SaveOrderRequest(
    string? CustomerId,
    IReadOnlyList<SaveOrderLineRequest>? Lines,
    string? Status = "Draft",
    string? Customer = null)
{
    public string EffectiveCustomerId =>
        !string.IsNullOrWhiteSpace(CustomerId) ? CustomerId.Trim() : (Customer?.Trim() ?? string.Empty);
}
