namespace Api.Errors;

using System.Text.Json;
using Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public sealed class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            DomainException domain => (409, "Порушення бізнес-правила", domain.Message),
            DbUpdateException { InnerException: SqliteException { SqliteExtendedErrorCode: 1555 or 2067 } }
                => (409, "Конфлікт даних", "Запис з таким ідентифікатором або унікальним ключем уже існує."),
            InvalidOperationException duplicate when duplicate.Message.Contains("уже існує")
                => (409, "Конфлікт даних", duplicate.Message),
            BadHttpRequestException request => (request.StatusCode, "Некоректний запит",
                "Тіло запиту відсутнє або має некоректний формат."),
            JsonException => (400, "Некоректний запит",
                "Неможливо розібрати JSON: перевірте типи полів та структуру."),
            _ => (500, "Внутрішня помилка сервера",
                "Виникла непередбачена помилка сервера. Спробуйте пізніше.")
        };

        var section = status switch
        {
            409 => "15.5.10",
            >= 500 => "15.6.1",
            _ => "15.5.1"
        };
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://tools.ietf.org/html/rfc9110#section-{section}",
            Instance = httpContext.Request.Path
        };
        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
