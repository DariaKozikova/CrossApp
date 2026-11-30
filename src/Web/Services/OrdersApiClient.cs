namespace Web.Services;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Web.Contracts;

public sealed class OrdersApiClient(HttpClient http)
{
    public Task<ApiResult<List<OrderModel>>> ListAsync() =>
        SendAsync<List<OrderModel>>(HttpMethod.Get, "api/orders");

    public Task<ApiResult<OrderModel>> FindAsync(string id) =>
        SendAsync<OrderModel>(HttpMethod.Get, $"api/orders/{Uri.EscapeDataString(id)}");

    public Task<ApiResult<OrderModel>> SaveAsync(OrderModel model, bool isNew) =>
        SendAsync<OrderModel>(isNew ? HttpMethod.Post : HttpMethod.Put,
            isNew ? "api/orders" : $"api/orders/{Uri.EscapeDataString(model.Id)}",
            new SaveOrderRequest(model.CustomerId, model.Lines, model.Status));

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null) request.Content = JsonContent.Create(body);
            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<T>();
                return data is null
                    ? new(false, Message: "API повернув порожню відповідь.")
                    : new(true, data);
            }
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new(false, Message: "Замовлення не знайдено. Можливо, його вже видалили.", NotFound: true);

            ProblemResponse? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(); }
            catch (JsonException) { /* An upstream error may return HTML instead of ProblemDetails. */ }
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
        catch (OperationCanceledException)
        {
            return new(false, Message: "API не відповів вчасно. Спробуйте ще раз.");
        }
        catch (JsonException)
        {
            return new(false, Message: "API повернув дані в неочікуваному форматі.");
        }
    }
}
