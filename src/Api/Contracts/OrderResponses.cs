namespace Api.Contracts;

using Core.Domain;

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

    public static Order ToDomain(this SaveOrderRequest request, string id, DateTime? createdAt = null)
    {
        var order = Order.Create(id, request.EffectiveCustomerId, createdAt);

        if (request.Lines != null)
        {
            foreach (var line in request.Lines)
            {
                order.AddLine(line.ProductId, line.Name, line.Price, line.Quantity);
            }
        }

        if (string.Equals(request.Status, "Confirmed", StringComparison.OrdinalIgnoreCase))
        {
            order.Confirm();
        }
        else if (string.Equals(request.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            order.Cancel();
        }

        return order;
    }
}
