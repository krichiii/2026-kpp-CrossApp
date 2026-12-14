using System.Text.Json;
using Api.Endpoints;
using Api.Handlers;
using Core;
using Core.Abstractions;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
var raw = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(raw);
var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";

if (!Path.IsPathRooted(csb.DataSource))
{ // відносний шлях - завжди від каталогу застосунку, не від cwd
    var full = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    csb.DataSource = full;
}

builder.Services.AddOpenApi();
// Єдиний формат помилок RFC 9457. Поза Development прибираємо будь-які деталі винятку (stack trace).
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    if (!ctx.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment())
    {
        ctx.ProblemDetails.Extensions.Remove("exception");
    }
});

builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<ICatalogStore, EfCatalogStore>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase); // явно, не покладаємось на дефолт
builder.Services.AddCors(o => o.AddPolicy("web", p => p.WithOrigins(webOrigin)
 .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapGet("/throw", () => { throw new InvalidOperationException("Тестовий виняток для перевірки ProblemDetails."); });
    app.MapGet("/throw-domain", () => { throw new DomainException("Конфлікт бізнес-правила: товар заблоковано для змін."); });
    using var scope = app.Services.CreateScope(); // після builder.Build()
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.UseCors("web"); // обов'язково до мапінгу маршрутів API
// Версіонування в шляху: поточний контракт — v1. Зміни, що ламають контракт, ідуть у нову групу /api/v2.
var v1 = app.MapGroup("/api/v1");
v1.MapProducts();

app.Run();

public partial class Program { }
