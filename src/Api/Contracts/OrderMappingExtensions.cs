namespace Api.Contracts;

using Core.Domain;
using Core.Dto;
using CrossApp.Contracts;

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
