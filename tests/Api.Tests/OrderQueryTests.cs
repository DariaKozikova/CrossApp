namespace Api.Tests;

using System.Net;
using System.Net.Http.Json;
using CrossApp.Contracts;
using Xunit;

public sealed class OrderQueryTests : IClassFixture<OrdersApiFactory>
{
    private readonly HttpClient http;
    public OrderQueryTests(OrdersApiFactory factory) => http = factory.CreateClient();

    [Fact]
    public async Task SearchAndSort_AreAppliedBeforePagination()
    {
        var customer = "QUERY-" + Guid.NewGuid().ToString("N");
        foreach (var price in new[] { 500m, 100m, 300m })
        {
            var response = await http.PostAsJsonAsync("/api/orders", new SaveOrderRequest(customer,
                [new("P-QUERY", "Пошуковий товар", price, 1)]));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        var first = await http.GetFromJsonAsync<PagedResult<OrderResponse>>(
            $"/api/orders?search={customer}&sortBy=total&descending=false&page=1&pageSize=2");
        Assert.Equal(3, first!.Total);
        Assert.Equal(new[] { 100m, 300m }, first.Items.Select(x => x.Total));
        Assert.All(first.Items, x => Assert.Equal(customer, x.CustomerId));
        var last = await http.GetFromJsonAsync<PagedResult<OrderResponse>>(
            $"/api/orders?search={customer}&sortBy=total&descending=false&page=2&pageSize=2");
        Assert.Equal(500m, Assert.Single(last!.Items).Total);
        var descending = await http.GetFromJsonAsync<PagedResult<OrderResponse>>(
            $"/api/orders?search={customer}&sortBy=total&descending=true&page=1&pageSize=2");
        Assert.Equal(new[] { 500m, 300m }, descending!.Items.Select(x => x.Total));
    }

    [Fact]
    public async Task InvalidSort_ReturnsValidationProblem()
    {
        var response = await http.GetAsync("/api/orders?sortBy=not-a-field");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        Assert.Contains("sortBy", problem!.Errors!.Keys);
    }

    [Fact]
    public async Task VeryLargePage_IsEmptyWithoutIntegerOverflow()
    {
        var page = await http.GetFromJsonAsync<PagedResult<OrderResponse>>(
            "/api/orders?page=2147483647&pageSize=100");
        Assert.Empty(page!.Items);
    }
}
