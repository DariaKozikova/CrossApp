namespace Core.Abstractions;

using Core.Domain;

public interface IAsyncOrderStore
{
    ValueTask<IReadOnlyList<Order>> ListAsync(CancellationToken ct = default);
    ValueTask<Order?> GetByIdAsync(string id, CancellationToken ct = default);
    ValueTask AddAsync(Order item, CancellationToken ct = default);
    ValueTask<Order?> UpdateAsync(string id, Func<Order, Order> update, CancellationToken ct = default);
    ValueTask<bool> RemoveAsync(string id, CancellationToken ct = default);
}
