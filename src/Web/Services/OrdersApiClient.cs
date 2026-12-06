namespace Web.Services;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Web.Contracts;
using CrossApp.Contracts;

public sealed class OrdersApiClient(HttpClient http)
{
    public async Task<ApiResult<List<OrderModel>>> ListAsync(CancellationToken ct = default)
    {
        var result = await SendAsync<List<OrderResponse>>(HttpMethod.Get, "api/orders", ct: ct);
        return new(result.Ok, result.Data?.Select(OrderModel.FromResponse).ToList(), result.Message, result.Errors, result.NotFound);
    }

    public Task<ApiResult<PagedResult<OrderResponse>>> SearchAsync(string? search, string sortBy,
        bool descending, int page, CancellationToken ct = default) =>
        SendAsync<PagedResult<OrderResponse>>(HttpMethod.Get,
            $"api/orders?page={page}&pageSize=20&search={Uri.EscapeDataString(search ?? "")}&sortBy={Uri.EscapeDataString(sortBy)}&descending={descending.ToString().ToLowerInvariant()}", ct: ct);

    public async Task<ApiResult<OrderModel>> FindAsync(string id, CancellationToken ct = default) =>
        ToModel(await SendAsync<OrderResponse>(HttpMethod.Get, $"api/orders/{Uri.EscapeDataString(id)}", ct: ct));

    public async Task<ApiResult<OrderModel>> SaveAsync(OrderModel model, bool isNew, CancellationToken ct = default) =>
        ToModel(await SendAsync<OrderResponse>(isNew ? HttpMethod.Post : HttpMethod.Put,
            isNew ? "api/orders" : $"api/orders/{Uri.EscapeDataString(model.Id)}",
            model.ToRequest(), ct));

    public Task<ApiResult<bool>> DeleteAsync(string id, CancellationToken ct = default) =>
        SendAsync<bool>(HttpMethod.Delete, $"api/orders/{Uri.EscapeDataString(id)}", ct: ct);

    private static ApiResult<OrderModel> ToModel(ApiResult<OrderResponse> result) =>
        new(result.Ok, result.Data is null ? null : OrderModel.FromResponse(result.Data), result.Message, result.Errors, result.NotFound);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body = null, CancellationToken ct = default)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null) request.Content = JsonContent.Create(body);
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NoContent) return new(true);
                var data = await response.Content.ReadFromJsonAsync<T>(ct);
                return data is null
                    ? new(false, Message: "API повернув порожню відповідь.")
                    : new(true, data);
            }
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new(false, Message: "Замовлення не знайдено. Можливо, його вже видалили.", NotFound: true);

            ProblemResponse? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(ct); }
            catch (JsonException) { }
            if (response.StatusCode == HttpStatusCode.BadRequest)
                return new(false, Message: "Дані не пройшли перевірку сервера.", Errors: problem?.Errors);
            if (response.StatusCode == HttpStatusCode.Conflict)
                return new(false, Message: problem?.Detail ?? "Зміни суперечать правилам замовлення.");
            return new(false, Message: $"API повернув помилку {(int)response.StatusCode}. Спробуйте пізніше.");
        }
        catch (HttpRequestException)
        {
            return new(false, Message: "API недоступний. Перевірте, чи запущено src/Api, і спробуйте ще раз.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new(false, Message: "API не відповів вчасно. Спробуйте ще раз.");
        }
        catch (JsonException)
        {
            return new(false, Message: "API повернув дані в неочікуваному форматі.");
        }
    }
}
