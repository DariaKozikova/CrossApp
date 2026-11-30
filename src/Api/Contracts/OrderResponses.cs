namespace Api.Contracts;

using Core.Domain;
using Core.Dto;

public sealed record OrderLineResponse(
    string ProductId,
    string Name,
    decimal Price,
    int Quantity,
    decimal Total);

public sealed record OrderResponse(
    string Id,
    string CustomerId,
    string Status,
    decimal Total,
    DateTime CreatedAt,
    IReadOnlyList<OrderLineResponse> Lines);

public sealed record OrderTotalResponse(
    string OrderId,
    decimal Total,
    int LinesCount,
    string Currency);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PageSize);

public static class OrderMappingExtensions
{
    public static OrderResponse ToResponse(this Order order)
    {
        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.Total,
            order.CreatedAt,
            order.Lines.Select(l => new OrderLineResponse(
                l.ProductId,
                l.Name,
                l.Price,
                l.Quantity,
                l.Price * l.Quantity)).ToList());
    }

    public static Order ToDomain(this SaveOrderRequest request, string id, DateTime? createdAt = null) =>
        Order.FromDto(new OrderDto(id, request.EffectiveCustomerId,
            (request.Lines ?? []).Select(l => new OrderLineDto(l.ProductId, l.Name, l.Price, l.Quantity)).ToList(),
            request.Status!, createdAt ?? DateTime.UtcNow));
}
