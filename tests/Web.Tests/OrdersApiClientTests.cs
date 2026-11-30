namespace Web.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Web.Contracts;
using Web.Services;
using Xunit;

public sealed class OrdersApiClientTests
{
    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => send(request);
    }

    private static OrdersApiClient Client(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) =>
        new(new HttpClient(new Handler(send)) { BaseAddress = new Uri("http://api.test/") });

    [Theory]
    [InlineData(true, "POST", "/api/orders")]
    [InlineData(false, "PUT", "/api/orders/ORD-TEST")]
    public async Task Save_UsesCorrectRouteAndEditableRequest(bool isNew, string method, string path)
    {
        var model = new OrderModel { Id = "ORD-TEST", CustomerId = "C-1", Total = 999m,
            Lines = [new() { ProductId = "P-1", Name = "Товар", Price = 100, Quantity = 2 }] };
        var client = Client(async request =>
        {
            Assert.Equal(method, request.Method.Method);
            Assert.Equal(path, request.RequestUri!.AbsolutePath);
            var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.Equal("C-1", json.RootElement.GetProperty("customerId").GetString());
            Assert.False(json.RootElement.TryGetProperty("total", out _));
            Assert.False(json.RootElement.TryGetProperty("createdAt", out _));
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(model) };
        });
        var result = await client.SaveAsync(model, isNew);
        Assert.True(result.Ok);
        Assert.Equal("ORD-TEST", result.Data!.Id);
    }

    [Fact]
    public async Task ValidationProblem_PreservesRootAndNestedFieldErrors()
    {
        var errors = new Dictionary<string, string[]> { ["EffectiveCustomerId"] = ["Задовгий Id"], ["Lines[0].Name"] = ["Задовга назва"] };
        var client = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
        { Content = JsonContent.Create(new { title = "Validation", errors }) }));
        var result = await client.SaveAsync(new(), true);
        Assert.False(result.Ok);
        Assert.Equal("Задовга назва", result.Errors!["Lines[0].Name"][0]);
        Assert.Contains("EffectiveCustomerId", result.Errors.Keys);
    }

    [Fact]
    public async Task Conflict_ShowsDomainDetail()
    {
        var client = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict)
        { Content = JsonContent.Create(new { title = "Конфлікт", detail = "Замовлення вже підтверджено" }) }));
        var result = await client.SaveAsync(new(), false);
        Assert.False(result.Ok);
        Assert.Equal("Замовлення вже підтверджено", result.Message);
    }

    [Fact]
    public async Task MissingOrder_ReturnsFriendlyNotFound()
    {
        var client = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        var result = await client.FindAsync("missing");
        Assert.True(result.NotFound);
        Assert.Contains("не знайдено", result.Message);
    }

    [Fact]
    public async Task UnavailableApi_ReturnsMessageInsteadOfThrowing()
    {
        var client = Client(_ => throw new HttpRequestException("Connection refused"));
        Assert.Contains("API недоступний", (await client.ListAsync()).Message);
        Assert.Contains("API недоступний", (await client.FindAsync("missing")).Message);
        Assert.Contains("API недоступний", (await client.SaveAsync(new(), true)).Message);
    }

    [Fact]
    public async Task EmptyList_IsSuccessful()
    {
        var client = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        { Content = JsonContent.Create(Array.Empty<OrderModel>()) }));
        var result = await client.ListAsync();
        Assert.True(result.Ok);
        Assert.Empty(result.Data!);
    }

    [Fact]
    public async Task UnexpectedHtml_ReturnsFriendlyError()
    {
        var client = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
        { Content = new StringContent("<html>error</html>") }));
        Assert.Contains("500", (await client.ListAsync()).Message);
    }
}
