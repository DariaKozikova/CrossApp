namespace Core.Tests;

using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Core.Storage;

public sealed class AsyncOrderStoreTests
{
    [Theory]
    [InlineData("list")]
    [InlineData("get")]
    [InlineData("add")]
    [InlineData("update")]
    [InlineData("remove")]
    public async Task CancelledOperation_KeepsStoreUnchanged(string operation)
    {
        var order = Order.Create("O-1", "C-1");
        IAsyncOrderStore store = new InMemoryOrderStore([order]);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation switch
        {
            "list" => store.ListAsync(cts.Token).AsTask(),
            "get" => store.GetByIdAsync(order.Id, cts.Token).AsTask(),
            "add" => store.AddAsync(Order.Create("O-2", "C-2"), cts.Token).AsTask(),
            "update" => store.UpdateAsync(order.Id, item => item, cts.Token).AsTask(),
            _ => store.RemoveAsync(order.Id, cts.Token).AsTask()
        });

        Assert.Single(await store.ListAsync());
        Assert.Equal(OrderStatus.Draft, (await store.GetByIdAsync(order.Id))!.Status);
    }

    [Fact]
    public async Task FailedUpdate_KeepsOriginalOrderUnchanged()
    {
        var order = Order.Create("O-1", "C-1");
        order.AddLine("P-1", "Товар", 10m, 1);
        IAsyncOrderStore store = new InMemoryOrderStore([order]);

        await Assert.ThrowsAsync<DomainException>(() => store.UpdateAsync(order.Id, item =>
        {
            item.Confirm();
            throw new DomainException("Відмова після зміни копії.");
        }).AsTask());

        Assert.Equal(OrderStatus.Draft, (await store.GetByIdAsync(order.Id))!.Status);
    }

    [Fact]
    public void LegacyDto_WithoutDate_HasStableFallbackDate()
    {
        var dto = new OrderDto("OLD-1", "C-1", [], "Draft");
        var order = Order.FromDto(dto);

        Assert.Equal(DateTime.UnixEpoch, order.CreatedAt);
        Assert.Equal(order.CreatedAt, Order.FromDto(order.ToDto()).CreatedAt);
    }
}
