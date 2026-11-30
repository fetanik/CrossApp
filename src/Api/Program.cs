using Api.Contracts;
using Api.Endpoints;
using Api.Errors;
using Api.OpenApi;
using Api.Services;
using Api.Validation;
using Core.Abstractions;
using Core.Services;
using Core.Storage;
using FluentValidation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<SafeExceptionHandler>();
builder.Services.AddSingleton<ILibraryStore, InMemoryLibraryStore>();
builder.Services.AddSingleton<LendingService>();
builder.Services.AddSingleton<BookCatalog>();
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

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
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
