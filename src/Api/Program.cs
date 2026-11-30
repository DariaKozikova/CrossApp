using Api.Endpoints;
using Api.Errors;
using Api.Validation;
using Core.Abstractions;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
var webOrigin = builder.Configuration["Cors:WebOrigin"]
    ?? throw new InvalidOperationException("Не задано Cors:WebOrigin.");
builder.Services.AddCors(options => options.AddPolicy("web", policy =>
    policy.WithOrigins(webOrigin).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddValidatorsFromAssemblyContaining<SaveOrderRequestValidator>();

var raw = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(raw);
if (csb.DataSource != ":memory:" && !string.IsNullOrEmpty(csb.DataSource))
{
    // відносний шлях - завжди від каталогу застосунку, не від cwd
    var full = Path.GetFullPath(csb.DataSource, builder.Environment.ContentRootPath);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    csb.DataSource = full;
}

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<EfOrderStore>();
builder.Services.AddScoped<IOrderStore>(sp => sp.GetRequiredService<EfOrderStore>());
builder.Services.AddScoped<IAsyncOrderStore>(sp => sp.GetRequiredService<EfOrderStore>());
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.WriteIndented = true);

var app = builder.Build();
app.Logger.LogInformation("SQLite database: {DatabasePath}", csb.DataSource);

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("web");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (app.Environment.IsDevelopment())
    {
        db.Database.Migrate();
    }
    else if (db.Database.GetPendingMigrations().Any())
    {
        throw new InvalidOperationException(
            "База даних потребує міграцій. Виконайте: dotnet ef database update " +
            "--project src/Infrastructure --startup-project src/Api. " +
            $"Файл бази: {csb.DataSource}");
    }

    if (builder.Configuration.GetValue("SeedDemoData", true) && !db.Orders.Any())
    {
        var store = scope.ServiceProvider.GetRequiredService<EfOrderStore>();
        foreach (var sample in Core.SampleData.Orders())
            store.Add(sample);
    }
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapOrders();

app.Run();

public partial class Program { }
