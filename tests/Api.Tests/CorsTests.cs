namespace Api.Tests;

using System.Net;
using Xunit;

public sealed class CorsTests : IClassFixture<OrdersApiFactory>
{
    private readonly HttpClient client;
    public CorsTests(OrdersApiFactory factory) => client = factory.CreateClient();

    [Theory]
    [InlineData("http://localhost:5090", true)]
    [InlineData("http://untrusted.test", false)]
    public async Task Preflight_OnlyAllowsConfiguredOrigin(string origin, bool allowed)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/orders");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        if (allowed) Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
