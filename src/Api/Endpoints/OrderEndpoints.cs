namespace Api.Endpoints;

using System.Security.Cryptography;
using Api.Contracts;
using Api.Validation;
using Core.Abstractions;
using Microsoft.AspNetCore.Http.HttpResults;

public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");

        group.MapGet("/", async (IAsyncOrderStore store, int? page, int? pageSize, string? search, CancellationToken ct) =>
        {
            var all = await store.ListAsync(ct);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                all = all.Where(o =>
                    o.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.Status.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.Lines.Any(l => l.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                     l.ProductId.Contains(term, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            if (page.HasValue || pageSize.HasValue || !string.IsNullOrWhiteSpace(search))
            {
                var currentPage = Math.Max(1, page ?? 1);
                var size = Math.Clamp(pageSize ?? 20, 1, 100);
                var total = all.Count;
                var items = all.Skip((currentPage - 1) * size).Take(size).Select(o => o.ToResponse()).ToList();

                return Results.Ok(new PagedResult<OrderResponse>(items, total, currentPage, size));
            }

            return Results.Ok(all.Select(o => o.ToResponse()).ToList());
        });

        group.MapGet("/{id}", async Task<Results<Ok<OrderResponse>, NotFound>> (string id, IAsyncOrderStore store, CancellationToken ct) =>
            await store.GetByIdAsync(id, ct) is { } found
                ? TypedResults.Ok(found.ToResponse())
                : TypedResults.NotFound());

        group.MapPost("/", async (SaveOrderRequest request, IAsyncOrderStore store, CancellationToken ct) =>
        {
            var id = "ORD-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(3)).ToLowerInvariant();
            var created = request.ToDomain(id);
            await store.AddAsync(created, ct);

            return Results.Created($"/api/orders/{created.Id}", created.ToResponse());
        })
        .AddEndpointFilter<ValidationFilter<SaveOrderRequest>>();

        group.MapPut("/{id}", async (string id, SaveOrderRequest request, IAsyncOrderStore store, CancellationToken ct) =>
        {
            var replacement = await store.UpdateAsync(id,
                existing => request.ToDomain(existing.Id, existing.CreatedAt), ct);
            return replacement is null ? Results.NotFound() : Results.Ok(replacement.ToResponse());
        })
        .AddEndpointFilter<ValidationFilter<SaveOrderRequest>>();

        group.MapDelete("/{id}", async Task<Results<NoContent, NotFound>> (string id, IAsyncOrderStore store, CancellationToken ct) =>
            await store.RemoveAsync(id, ct)
                ? TypedResults.NoContent()
                : TypedResults.NotFound());

        group.MapGet("/{id}/total", async Task<Results<Ok<OrderTotalResponse>, NotFound>> (string id, IAsyncOrderStore store, CancellationToken ct) =>
            await store.GetByIdAsync(id, ct) is { } found
                ? TypedResults.Ok(new OrderTotalResponse(found.Id, found.Total, found.Lines.Count, "UAH"))
                : TypedResults.NotFound());

        group.MapPost("/{id}/confirm", async Task<Results<Ok<OrderResponse>, NotFound>> (string id, IAsyncOrderStore store, CancellationToken ct) =>
        {
            var order = await store.UpdateAsync(id, existing =>
            {
                existing.Confirm();
                return existing;
            }, ct);
            return order is null ? TypedResults.NotFound() : TypedResults.Ok(order.ToResponse());
        });
    }
}
