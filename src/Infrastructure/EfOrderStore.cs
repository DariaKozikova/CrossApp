namespace Infrastructure;

using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class EfOrderStore(AppDbContext db) : IOrderStore, IAsyncOrderStore
{
    private static Order ToDomain(OrderRow row) => Order.FromDto(new OrderDto(
        row.Id, row.CustomerId,
        row.Lines.Select(l => new OrderLineDto(l.ProductId, l.Name, l.Price, l.Quantity)).ToList(),
        row.Status, row.CreatedAt));

    private static List<OrderLineRow> ToLines(Order order) => order.Lines.Select(l => new OrderLineRow
    {
        OrderId = order.Id,
        ProductId = l.ProductId,
        Name = l.Name,
        Price = l.Price,
        Quantity = l.Quantity
    }).ToList();

    private void ApplyUpdate(OrderRow row, Order order)
    {
        if (order.Id != row.Id)
            throw new ArgumentException("ID замовлення не можна змінювати.", nameof(order));
        row.CustomerId = order.CustomerId;
        row.Status = order.Status.ToString();
        db.OrderLines.RemoveRange(row.Lines);
        row.Lines = ToLines(order);
    }

    private static OrderRow ToRow(Order o) => new()
    {
        Id = o.Id,
        CustomerId = o.CustomerId,
        Status = o.Status.ToString(),
        CreatedAt = o.CreatedAt,
        Lines = ToLines(o)
    };

    // --- IOrderStore (Синхронний контракт) ---

    public IReadOnlyList<Order> List() =>
        db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .OrderByDescending(o => o.CreatedAt)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public Order? GetById(string id) =>
        db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .SingleOrDefault(o => o.Id == id) is { } row
            ? ToDomain(row)
            : null;

    public IReadOnlyList<Order> Find(Func<Order, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return List().Where(predicate).ToList();
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (db.Orders.Any(o => o.Id == item.Id))
            throw new InvalidOperationException($"Запис з id={item.Id} уже існує.");

        db.Orders.Add(ToRow(item));
        db.SaveChanges();
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var row = db.Orders.Include(o => o.Lines).SingleOrDefault(o => o.Id == item.Id);
        if (row is null)
            throw new InvalidOperationException($"Запис з id={item.Id} не знайдено.");

        ApplyUpdate(row, item);

        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.Orders.Include(o => o.Lines).SingleOrDefault(o => o.Id == id);
        if (row is null) return false;

        db.Orders.Remove(row);
        db.SaveChanges();
        return true;
    }

    // --- IAsyncOrderStore (Асинхронний контракт) ---

    public async ValueTask<IReadOnlyList<Order>> ListAsync(CancellationToken ct = default)
    {
        var rows = await db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);

        return rows.Select(ToDomain).ToList();
    }

    public async ValueTask<Order?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var row = await db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .SingleOrDefaultAsync(o => o.Id == id, ct);

        return row is { } ? ToDomain(row) : null;
    }

    public async ValueTask AddAsync(Order item, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (await db.Orders.AnyAsync(o => o.Id == item.Id, ct))
            throw new InvalidOperationException($"Запис з id={item.Id} уже існує.");

        await db.Orders.AddAsync(ToRow(item), ct);
        await db.SaveChangesAsync(ct);
    }

    public async ValueTask<Order?> UpdateAsync(string id, Func<Order, Order> update, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        // SQLite starts a write transaction before the read, so concurrent
        // updates cannot both act on the same old order status.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var row = await db.Orders.Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == id, ct);
        if (row is null) return null;

        var domain = ToDomain(row);
        var updated = update(domain);
        ApplyUpdate(row, updated);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return updated;
    }

    public async ValueTask<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        var row = await db.Orders.Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == id, ct);
        if (row is null) return false;

        db.Orders.Remove(row);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
