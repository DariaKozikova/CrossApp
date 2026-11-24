using Core.Dto;

namespace Core.Domain;

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    public string Id { get; }
    public string CustomerId { get; }
    public DateTime CreatedAt { get; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public OrderStatus Status { get; private set; }

    public decimal Total => _lines.Sum(l => l.Price * l.Quantity);

    private Order(string id, string customerId, DateTime createdAt)
    {
        Id = id;
        CustomerId = customerId;
        CreatedAt = createdAt;
        Status = OrderStatus.Draft;
    }

    public static Order Create(string id, string customerId, DateTime? createdAt = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ідентифікатор замовлення обов'язковий", nameof(id));

        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentException("Ідентифікатор клієнта обов'язковий", nameof(customerId));

        return new Order(id.Trim(), customerId.Trim(), createdAt ?? DateTime.UtcNow);
    }

    public void AddLine(string productId, string name, decimal price, int quantity)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException(
                $"Замовлення {Id} має статус {Status}, рядки можна додавати лише в стані Draft");

        var line = OrderLine.Create(productId, name, price, quantity);
        _lines.Add(line);
    }

    public void Confirm()
    {
        var next = Status switch
        {
            OrderStatus.Draft => OrderStatus.Confirmed,
            OrderStatus.Confirmed => throw new DomainException($"Замовлення {Id} вже підтверджено"),
            OrderStatus.Cancelled => throw new DomainException($"Не можна підтвердити скасоване замовлення {Id}"),
            _ => throw new DomainException($"Замовлення {Id} має невідомий стан {Status}")
        };

        if (_lines.Count == 0)
            throw new DomainException($"Неможливо підтвердити порожнє замовлення {Id}");

        Status = next;
    }

    public void Cancel()
    {
        var next = Status switch
        {
            OrderStatus.Draft => OrderStatus.Cancelled,
            OrderStatus.Confirmed => throw new DomainException($"Замовлення {Id} вже підтверджено, скасування неможливе"),
            OrderStatus.Cancelled => throw new DomainException($"Замовлення {Id} вже скасоване"),
            _ => throw new DomainException($"Замовлення {Id} має невідомий стан {Status}")
        };

        Status = next;
    }

    public OrderDto ToDto() =>
        new(Id, CustomerId, _lines.Select(l => l.ToDto()).ToList(), Status.ToString(), CreatedAt);

    public static Order FromDto(OrderDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!Enum.TryParse<OrderStatus>(dto.Status, ignoreCase: true, out var status)
            || !Enum.IsDefined(status))
            throw new ArgumentException(
                $"Невідомий статус замовлення '{dto.Status}' у {dto.Id}", nameof(dto));

        var order = Create(dto.Id, dto.CustomerId, dto.CreatedAt ?? DateTime.UnixEpoch);

        foreach (var lineDto in dto.Lines ?? [])
        {
            if (lineDto is null)
                throw new ArgumentException("Порожній рядок замовлення.", nameof(dto));

            order.AddLine(lineDto.ProductId, lineDto.Name, lineDto.Price, lineDto.Quantity);
        }

        switch (status)
        {
            case OrderStatus.Confirmed: order.Confirm(); break;
            case OrderStatus.Cancelled: order.Cancel(); break;
        }

        return order;
    }

    public override string ToString() =>
        $"Замовлення {Id} (Клієнт {CustomerId}) — {Status}, Сума: {Total:F2}, Рядків: {Lines.Count}";
}
