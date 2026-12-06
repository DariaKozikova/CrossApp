namespace Api.Tests;

using System.Net;
using System.Net.Http.Json;
using CrossApp.Contracts;
using global::Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class SqlitePersistenceTests
{
    [Fact]
    public async Task Order_SurvivesHostRestart_AndDeleteCascadesToLines()
    {
        var path = Path.Combine(Path.GetTempPath(), $"crossapp-restart-{Guid.NewGuid():N}.db");
        WebApplicationFactory<Program> CreateHost() => new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ConnectionStrings:AppDb", $"Data Source={path};Pooling=False");
            });

        try
        {
            OrderResponse created;
            using (var firstHost = CreateHost())
            using (var client = firstHost.CreateClient())
            {
                var response = await client.PostAsJsonAsync("/api/orders",
                    new SaveOrderRequest("C-PERSIST", [new("P-1", "Клавіатура", 500m, 2)]));
                Assert.Equal(HttpStatusCode.Created, response.StatusCode);
                created = (await response.Content.ReadFromJsonAsync<OrderResponse>())!;
                Assert.NotNull(created);
            }

            using var secondHost = CreateHost();
            using var secondClient = secondHost.CreateClient();
            var saved = await secondClient.GetFromJsonAsync<OrderResponse>($"/api/orders/{created.Id}");
            Assert.NotNull(saved);
            Assert.Equal(created.CreatedAt, saved.CreatedAt);
            Assert.Equal(1000m, saved.Total);
            Assert.Single(saved.Lines);
            Assert.Equal("Клавіатура", saved.Lines[0].Name);

            var deleted = await secondClient.DeleteAsync($"/api/orders/{created.Id}");
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await secondClient.GetAsync($"/api/orders/{created.Id}")).StatusCode);
            using var scope = secondHost.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await db.OrderLines.AnyAsync(line => line.OrderId == created.Id));
            Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
                File.Delete(path + suffix);
        }
    }
}
