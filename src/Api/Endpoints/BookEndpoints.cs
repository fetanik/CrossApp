using Api.Contracts;
using Api.Errors;
using Api.Services;
using Api.Validation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class BookEndpoints
{
    public static IEndpointRouteBuilder MapBookEndpoints(
        this IEndpointRouteBuilder app,
        string routePrefix)
    {
        string nameSuffix = routePrefix.Contains("/v1", StringComparison.Ordinal)
            ? "V1"
            : "";

        RouteGroupBuilder group = app.MapGroup($"{routePrefix}/books")
            .WithTags(nameSuffix.Length == 0 ? "Books" : "Books v1");

        group.MapGet("/", ListBooks)
            .WithName("ListBooks" + nameSuffix)
            .WithSummary("Список примірників")
            .WithDescription(
                "Без page, pageSize і search повертає JSON-масив. " +
                "Якщо передано хоча б один із цих параметрів, відповідь має вигляд { items, total }. " +
                "author фільтрує автора в обох режимах. " +
                $"Типові значення: page={BookLimits.DefaultPage}, pageSize={BookLimits.DefaultPageSize}, " +
                $"максимальний pageSize={BookLimits.MaxPageSize}. " +
                "Сортування стабільне: назва, потім id.")
            .Produces<BookDto[]>(StatusCodes.Status200OK)
            .Produces<PagedResponse<BookDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetBook)
            .WithName("GetBook" + nameSuffix)
            .WithSummary("Примірник за ідентифікатором")
            .Produces<BookDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", (SaveBookRequest request, BookCatalog catalog, CancellationToken cancellationToken) =>
                CreateBook(request, catalog, routePrefix, cancellationToken))
            .WithName("CreateBook" + nameSuffix)
            .WithSummary("Створити один фізичний примірник")
            .Produces<BookDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .AddEndpointFilter<SaveBookValidationFilter>();

        group.MapPut("/{id}", ReplaceBook)
            .WithName("ReplaceBook" + nameSuffix)
            .WithSummary("Замінити бібліографічні дані примірника")
            .Produces<BookDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AddEndpointFilter<SaveBookValidationFilter>();

        group.MapDelete("/{id}", DeleteBook)
            .WithName("DeleteBook" + nameSuffix)
            .WithSummary("Видалити примірник, якого немає у читача")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static Results<Ok<BookDto[]>, Ok<PagedResponse<BookDto>>, ValidationProblem> ListBooks(
        BookCatalog catalog,
        string? author,
        int? page,
        int? pageSize,
        string? search,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        BookQuery query = catalog.Query(author, page, pageSize, search);

        if (query.IsInvalid)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [query.ErrorField!] = [query.Error!]
            });
        }

        if (query.IsPaged)
        {
            Ok<PagedResponse<BookDto>> paged = TypedResults.Ok(
                new PagedResponse<BookDto>(query.Items, query.Total));
            return paged;
        }

        Ok<BookDto[]> list = TypedResults.Ok(query.Items.ToArray());
        return list;
    }

    private static Results<Ok<BookDto>, ProblemHttpResult> GetBook(
        string id,
        BookCatalog catalog,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        BookDto? book = catalog.FindDto(id);
        return book is null
            ? ApiProblems.NotFound($"Примірник з id={id} не знайдено.")
            : TypedResults.Ok(book);
    }

    private static Created<BookDto> CreateBook(
        SaveBookRequest request,
        BookCatalog catalog,
        string routePrefix,
        CancellationToken cancellationToken)
    {
        Core.Domain.BookCopy copy = catalog.Create(request, cancellationToken);
        BookDto dto = catalog.ToDto(copy);
        return TypedResults.Created($"{routePrefix}/books/{copy.Id}", dto);
    }

    private static Results<Ok<BookDto>, ProblemHttpResult, ValidationProblem> ReplaceBook(
        string id,
        SaveBookRequest request,
        BookCatalog catalog,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Id) &&
            !string.Equals(request.Id, id, StringComparison.OrdinalIgnoreCase))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["id"] = ["Ідентифікатор у тілі не збігається з ідентифікатором у маршруті."]
            });
        }

        Core.Domain.BookCopy? updated = catalog.Replace(id, request, cancellationToken);

        if (updated is null)
        {
            return ApiProblems.NotFound($"Примірник з id={id} не знайдено.");
        }

        return TypedResults.Ok(catalog.ToDto(updated));
    }

    private static Results<NoContent, ProblemHttpResult> DeleteBook(
        string id,
        BookCatalog catalog,
        CancellationToken cancellationToken)
    {
        bool removed = catalog.Delete(id, cancellationToken);
        return removed
            ? TypedResults.NoContent()
            : ApiProblems.NotFound($"Примірник з id={id} не знайдено.");
    }
}
