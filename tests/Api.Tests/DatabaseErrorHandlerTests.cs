namespace Api.Tests;

using Api.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class DatabaseErrorHandlerTests
{
    [Theory]
    [InlineData(19, 1555, 409)]
    [InlineData(19, 2067, 409)]
    [InlineData(19, 787, 500)]
    [InlineData(14, 14, 500)]
    public async Task OnlyUniqueConstraintErrors_AreReportedAsDuplicate(int code, int extendedCode, int expected)
    {
        using var services = new ServiceCollection().AddLogging().AddOptions().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = new MemoryStream();
        var error = new DbUpdateException("Database write failed",
            new SqliteException("SQLite error", code, extendedCode));

        Assert.True(await new DomainExceptionHandler().TryHandleAsync(context, error, default));
        Assert.Equal(expected, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Equal(expected == 409, body.Contains("Конфлікт даних"));
    }
}
