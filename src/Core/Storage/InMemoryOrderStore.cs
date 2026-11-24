namespace Core.Storage;

using Core.Abstractions;
using Core.Domain;

public sealed class InMemoryOrderStore(IEnumerable<Order>? seed = null) : IOrderStore, IAsyncOrderStore
{
    private readonly object _lock = new();
    private readonly Dictionary<string, Order> _items =
        (seed ?? []).ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);

    public ValueTask<IReadOnlyList<Order>> ListAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return ValueTask.FromResult(List());
    }

    public ValueTask<Order?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return ValueTask.FromResult(GetById(id));
    }

    public ValueTask AddAsync(Order item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Add(item);
        return ValueTask.CompletedTask;
    }

    public ValueTask<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Remove(id));
    }

    public ValueTask<Order?> UpdateAsync(string id, Func<Order, Order> update, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        lock (_lock)
        {
            ct.ThrowIfCancellationRequested();
            if (!_items.TryGetValue(id, out var existing))
                return ValueTask.FromResult<Order?>(null);

            var replacement = update(Order.FromDto(existing.ToDto()));
            if (replacement.Id != existing.Id)
                throw new ArgumentException("ID замовлення не можна змінювати.", nameof(update));

            ct.ThrowIfCancellationRequested();
            _items[id] = replacement;
            return ValueTask.FromResult<Order?>(replacement);
        }
    }

    public IReadOnlyList<Order> List()
    {
        lock (_lock)
        {
            return _items.Values.ToList();
        }
    }

    public Order? GetById(string id)
    {
        lock (_lock)
        {
            return _items.GetValueOrDefault(id);
        }
    }

    public IReadOnlyList<Order> Find(Func<Order, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        lock (_lock)
        {
            return _items.Values.Where(predicate).ToList();
        }
    }

    public void Update(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_lock)
        {
            if (!_items.ContainsKey(item.Id))
                throw new InvalidOperationException($"Запис з id={item.Id} не знайдено.");
            _items[item.Id] = item;
        }
    }

    public bool Remove(string id)
    {
        lock (_lock)
        {
            return _items.Remove(id);
        }
    }

    public void Add(Order item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_lock)
        {
            if (_items.ContainsKey(item.Id))
                throw new InvalidOperationException($"Запис з id={item.Id} уже існує.");
            _items.Add(item.Id, item);
        }
    }
}
