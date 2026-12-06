namespace CrossApp.Contracts;

public sealed record OrderLineResponse(string ProductId, string Name, decimal Price, int Quantity, decimal Total);
public sealed record OrderResponse(string Id, string CustomerId, string Status, decimal Total,
    DateTime CreatedAt, IReadOnlyList<OrderLineResponse> Lines);
public sealed record OrderTotalResponse(string OrderId, decimal Total, int LinesCount, string Currency);
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
public sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
