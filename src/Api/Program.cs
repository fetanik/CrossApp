using Api.Contracts;
using Api.Endpoints;
using Api.Errors;
using Api.OpenApi;
using Api.Services;
using Api.Validation;
using Core.Abstractions;
using Core.Services;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

string connectionString = SqliteDatabasePath.Resolve(
    builder.Configuration.GetConnectionString("AppDb"),
    builder.Environment.ContentRootPath);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<SafeExceptionHandler>();
builder.Services.AddDbContext<AppDbContext>(
    options => options.UseSqlite(connectionString));
builder.Services.AddScoped<ILibraryStore, EfLibraryStore>();
builder.Services.AddScoped<LendingService>();
builder.Services.AddScoped<BookCatalog>();
builder.Services.AddScoped<IValidator<SaveBookRequest>, SaveBookRequestValidator>();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});
builder.Services.AddOpenApi(options =>
{
    options.AddOperationTransformer<BookOpenApiTransformer>();
});

var app = builder.Build();

app.Logger.LogInformation(
    "Файл бази SQLite: {Path}",
    new SqliteConnectionStringBuilder(connectionString).DataSource);

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    using (IServiceScope scope = app.Services.CreateScope())
    {
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
    }

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" }))
    .WithTags("Health")
    .WithSummary("Перевірка доступності")
    .Produces(StatusCodes.Status200OK);

app.MapBookEndpoints();

app.Run();

public partial class Program;
