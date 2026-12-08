namespace Api.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrossApp.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class OrdersApiIntegrationTests : IClassFixture<OrdersApiFactory>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public OrdersApiIntegrationTests(OrdersApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreatedAt_RemainsUnchanged_AfterReadsAndRepeatedPut()
    {
        var request = new SaveOrderRequest("C-DATE", [new("P-1", "Товар", 10m, 1)]);
        var beforeCreation = DateTime.UtcNow;
        var post = await _client.PostAsJsonAsync("/api/orders", request);
        var created = await post.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(created);
        Assert.InRange(created.CreatedAt, beforeCreation, DateTime.UtcNow);

        var updatedRequest = request with { Lines = [new("P-1", "Оновлений товар", 20m, 2)] };
        for (var i = 0; i < 2; i++)
        {
            var read = await _client.GetFromJsonAsync<OrderResponse>($"/api/orders/{created.Id}");
            Assert.Equal(created.CreatedAt, read!.CreatedAt);

            var put = await _client.PutAsJsonAsync($"/api/orders/{created.Id}", updatedRequest);
            Assert.Equal(HttpStatusCode.OK, put.StatusCode);
            var updated = await put.Content.ReadFromJsonAsync<OrderResponse>();
            Assert.Equal(created.CreatedAt, updated!.CreatedAt);
            Assert.Equal(40m, updated.Total);
        }
    }

    [Theory]
    [InlineData("Unknown")]
    [InlineData("1")]
    [InlineData("")]
    [InlineData(null)]
    public async Task InvalidStatus_Returns400_ForPostAndPut(string? status)
    {
        var request = new SaveOrderRequest("C-STATUS", [new("P-1", "Товар", 10m, 1)]);
        var post = await _client.PostAsJsonAsync("/api/orders", request);
        var created = await post.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(created);

        var invalid = request with { Status = status };
        var badPost = await _client.PostAsJsonAsync("/api/orders", invalid);
        var badPut = await _client.PutAsJsonAsync($"/api/orders/{created.Id}", invalid);
        foreach (var response in new[] { badPost, badPut })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
            Assert.Contains("Status", problem!.Errors.Keys);
        }

        var saved = await _client.GetFromJsonAsync<OrderResponse>($"/api/orders/{created.Id}");
        Assert.Equal("Draft", saved!.Status);
    }

    [Fact]
    public async Task NullLine_Returns400_ForPostAndPut()
    {
        var request = new SaveOrderRequest("C-NULL", [new("P-1", "Товар", 10m, 1)]);
        var post = await _client.PostAsJsonAsync("/api/orders", request);
        var created = await post.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(created);

        var invalid = request with { Lines = [null!] };
        var badPost = await _client.PostAsJsonAsync("/api/orders", invalid);
        var badPut = await _client.PutAsJsonAsync($"/api/orders/{created.Id}", invalid);
        foreach (var response in new[] { badPost, badPut })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
            Assert.Contains("Lines[0]", problem!.Errors.Keys);
        }
    }

    [Fact]
    public async Task ConcurrentConfirm_SucceedsExactlyOnce()
    {
        var request = new SaveOrderRequest("C-CONCURRENT", [new("P-1", "Товар", 10m, 1)]);
        var post = await _client.PostAsJsonAsync("/api/orders", request);
        var created = await post.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(created);

        var responses = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => _client.PostAsync($"/api/orders/{created.Id}/confirm", null)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        var saved = await _client.GetFromJsonAsync<OrderResponse>($"/api/orders/{created.Id}");
        Assert.Equal("Confirmed", saved!.Status);
        Assert.Equal(created.CreatedAt, saved.CreatedAt);
    }

    [Fact]
    public async Task Post_ValidOrder_Returns201Created_AndGetLocation_Returns200Ok()
    {
        var request = new SaveOrderRequest(
            CustomerId: "CUST-TEST-99",
            Lines: new List<SaveOrderLineRequest>
            {
                new("P-TEST-01", "Тестовий монітор", 12500m, 1)
            }
        );

        var postResponse = await _client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        Assert.NotNull(postResponse.Headers.Location);

        var createdOrder = await postResponse.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(createdOrder);
        Assert.Equal("CUST-TEST-99", createdOrder.CustomerId);
        Assert.Equal(12500m, createdOrder.Total);

        var getResponse = await _client.GetAsync(postResponse.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetchedOrder = await getResponse.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(fetchedOrder);
        Assert.Equal(createdOrder.Id, fetchedOrder.Id);
        Assert.Equal("CUST-TEST-99", fetchedOrder.CustomerId);
        Assert.Single(fetchedOrder.Lines);
    }

    [Fact]
    public async Task Post_InvalidOrder_Returns400BadRequest_ViaFluentValidationFilter()
    {
        var invalidRequest = new SaveOrderRequest(
            CustomerId: "",
            Lines: new List<SaveOrderLineRequest>
            {
                new("P-BAD", "", -50m, 0)
            }
        );

        var response = await _client.PostAsJsonAsync("/api/orders", invalidRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problemDetails = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(JsonOptions);
        Assert.NotNull(problemDetails);
        Assert.Contains("EffectiveCustomerId", problemDetails.Errors.Keys);
    }

    [Fact]
    public async Task Post_EmptyBody_Returns400BadRequest_Not500()
    {
        var content = new StringContent("", System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/orders", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidJsonQuantityNotNumber_Returns400BadRequest_Not500()
    {
        var rawJson = """
        {
            "customerId": "CUST-01",
            "lines": [
                {
                    "productId": "P-01",
                    "name": "Товар",
                    "price": 100,
                    "quantity": "abc"
                }
            ]
        }
        """;
        var content = new StringContent(rawJson, System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/orders", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_SearchByOrderId_FindsFullAndPartialIdIgnoringCase()
    {
        var request = new SaveOrderRequest("C-SEARCH", [new("P-SEARCH", "Товар", 10m, 1)]);
        var post = await _client.PostAsJsonAsync("/api/orders", request);
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        var created = await post.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(created);

        foreach (var term in new[] { created.Id, created.Id[4..].ToUpperInvariant() })
        {
            var response = await _client.GetAsync($"/api/orders?search={Uri.EscapeDataString(term)}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var paged = await response.Content.ReadFromJsonAsync<PagedResult<OrderResponse>>();
            Assert.NotNull(paged);
            Assert.Contains(paged.Items, o => o.Id == created.Id);
        }
    }

    [Fact]
    public async Task Get_WithPaginationAndSearch_ReturnsPagedResult()
    {
        var response = await _client.GetAsync("/api/orders?page=1&pageSize=2&search=CUST-01");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var paged = await response.Content.ReadFromJsonAsync<PagedResult<OrderResponse>>(JsonOptions);
        Assert.NotNull(paged);
        Assert.Equal(1, paged.Page);
        Assert.Equal(2, paged.PageSize);
        Assert.True(paged.Total >= 1);
        Assert.NotEmpty(paged.Items);
        Assert.All(paged.Items, o => Assert.Contains("CUST-01", o.CustomerId, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task PostConfirm_WhenAlreadyConfirmed_Returns409Conflict_ViaDomainExceptionHandler()
    {
        var request = new SaveOrderRequest(
            CustomerId: "CUST-CONFLICT",
            Lines: new List<SaveOrderLineRequest>
            {
                new("P-CONF", "Товар", 100m, 1)
            }
        );
        var postRes = await _client.PostAsJsonAsync("/api/orders", request);
        var created = await postRes.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(created);

        var firstConfirm = await _client.PostAsync($"/api/orders/{created.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, firstConfirm.StatusCode);

        var secondConfirm = await _client.PostAsync($"/api/orders/{created.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.Conflict, secondConfirm.StatusCode);
        var problem = await secondConfirm.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.Conflict, problem.Status);
        Assert.Equal("Порушення бізнес-правила", problem.Title);
        Assert.Contains("вже підтверджено", problem.Detail);
    }

    [Fact]
    public async Task Crud_FullLifecycle_PassesSuccessfully_AndSubsequentGet_Returns404NotFound()
    {
        var createRequest = new SaveOrderRequest(
            CustomerId: "CUST-CRUD",
            Lines: new List<SaveOrderLineRequest> { new("P-1", "Початковий товар", 100m, 2) }
        );
        var createRes = await _client.PostAsJsonAsync("/api/orders", createRequest);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(created);

        var readRes = await _client.GetAsync($"/api/orders/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, readRes.StatusCode);
        var read = await readRes.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(read);
        Assert.Equal("CUST-CRUD", read.CustomerId);

        var updateRequest = new SaveOrderRequest(
            CustomerId: "CUST-CRUD-MOD",
            Lines: new List<SaveOrderLineRequest> { new("P-1", "Оновлений товар", 150m, 3) }
        );
        var updateRes = await _client.PutAsJsonAsync($"/api/orders/{created.Id}", updateRequest);
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        var verifyUpdateRes = await _client.GetAsync($"/api/orders/{created.Id}");
        var updated = await verifyUpdateRes.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal("CUST-CRUD-MOD", updated.CustomerId);
        Assert.Equal(450m, updated.Total);

        var deleteRes = await _client.DeleteAsync($"/api/orders/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var notFoundRes = await _client.GetAsync($"/api/orders/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, notFoundRes.StatusCode);
    }

    [Fact]
    public async Task OpenApi_And_Scalar_AvailableInDevelopment()
    {
        var openApiRes = await _client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApiRes.StatusCode);
        var json = await openApiRes.Content.ReadAsStringAsync();
        Assert.Contains("/api/orders", json);
        Assert.Contains("/api/orders/{id}", json);

        var scalarRes = await _client.GetAsync("/scalar/v1");
        Assert.Equal(HttpStatusCode.OK, scalarRes.StatusCode);
    }

    [Fact]
    public async Task ErrorResponses_DoNotLeak_ExceptionClass_OrDiskPaths()
    {
        var content = new StringContent("{ invalid json", System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/orders", content);
        var responseText = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("Exception", responseText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("C:\\", responseText);
        Assert.DoesNotContain("/Users/", responseText);
    }

    [Fact]
    public async Task Store_DuplicateId_IsRejected()
    {
        var request = new SaveOrderRequest(
            CustomerId: "CUST-UNIQUE",
            Lines: new List<SaveOrderLineRequest> { new("P-1", "Товар", 100m, 1) }
        );
        var post1 = await _client.PostAsJsonAsync("/api/orders", request);
        Assert.Equal(HttpStatusCode.Created, post1.StatusCode);
        var created = await post1.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions);
        Assert.NotNull(created);

        using var scope = _factory.Services.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<Core.Abstractions.IOrderStore>();
        var duplicate = Core.Domain.Order.Create(created.Id, "CUST-OTHER");
        duplicate.AddLine("P-2", "Інший товар", 200m, 1);

        Action act = () => store.Add(duplicate);
        var ex = Assert.Throws<InvalidOperationException>(act);
        Assert.Contains("уже існує", ex.Message);
    }
}
