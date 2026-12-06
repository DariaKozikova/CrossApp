namespace Web.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Web.Contracts;
using Web.Services;
using CrossApp.Contracts;
using Xunit;

public sealed class OrdersApiClientTests
{
    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => send(request);
    }

    private sealed class CancelHandler(TaskCompletionSource started) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            started.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("Unreachable");
        }
    }

    [Fact]
    public async Task NavigationCancellation_AbortsRequestWithoutBecomingTimeoutMessage()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var http = new HttpClient(new CancelHandler(started)) { BaseAddress = new Uri("http://api.test/") };
        var client = new OrdersApiClient(http);
        using var cts = new CancellationTokenSource();
        var pending = client.SearchAsync("test", "total", true, 1, cts.Token);
        await started.Task;
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }

    [Fact]
    public async Task Search_SendsEncodedFiltersAndSortingToApi()
    {
        var client = Client(request =>
        {
            var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query);
            Assert.Equal("CUST & ?", query["search"]);
            Assert.Equal("total", query["sortBy"]);
            Assert.Equal("false", query["descending"]);
            Assert.Equal("2", query["page"]);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = JsonContent.Create(new PagedResult<OrderResponse>([], 0, 2, 20)) });
        });
        Assert.True((await client.SearchAsync("CUST & ?", "total", false, 2)).Ok);
    }

    [Fact]
    public async Task Delete_Handles204WithoutTryingToParseJson()
    {
        var client = Client(request =>
        {
            Assert.Equal(HttpMethod.Delete, request.Method);
            Assert.Equal("/api/orders/ORD-TEST", request.RequestUri!.AbsolutePath);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        });
        Assert.True((await client.DeleteAsync("ORD-TEST")).Ok);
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
