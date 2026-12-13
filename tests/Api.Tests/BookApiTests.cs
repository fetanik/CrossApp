using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Api.Contracts;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

[Collection("Api sequential")]
public class BookApiTests
{
    [Fact]
    public async Task Post_ValidBook_Returns201_AndGetByLocationReturns200()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage created = await client.PostAsJsonAsync("/api/books", ValidBody("kobzar-1"));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);

        HttpResponseMessage fetched = await client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);

        BookDto? book = await fetched.Content.ReadFromJsonAsync<BookDto>();
        Assert.NotNull(book);
        Assert.Equal("kobzar-1", book.Id);
        Assert.Equal("Кобзар", book.Title);
        Assert.Equal(1, book.Copies);
        Assert.False(book.IsIssued);
    }

    [Fact]
    public async Task GetList_Returns200()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/books", ValidBody("list-1"));

        HttpResponseMessage response = await client.GetAsync("/api/books");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        BookDto[]? books = await response.Content.ReadFromJsonAsync<BookDto[]>();
        Assert.NotNull(books);
        Assert.Contains(books, book => book.Id == "list-1");
    }

    [Fact]
    public async Task GetMissing_Returns404()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/books/missing-book");
        string text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertProblem(response);
        using JsonDocument document = JsonDocument.Parse(text);
        Assert.Equal(404, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Ресурс не знайдено", document.RootElement.GetProperty("title").GetString());
        Assert.False(document.RootElement.TryGetProperty("stackTrace", out _));
        AssertNoInternals(text);
    }

    [Fact]
    public async Task Post_InvalidBook_Returns400WithFieldErrors()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/books", new
        {
            isbn = "",
            title = "",
            author = "",
            year = 0,
            copies = 2
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertProblem(response);
        JsonElement body = await ReadJson(response);
        Assert.True(body.TryGetProperty("errors", out JsonElement errors));
        Assert.True(errors.TryGetProperty("title", out _));
        Assert.True(errors.TryGetProperty("author", out _));
        Assert.True(errors.TryGetProperty("isbn", out _));
        Assert.True(errors.TryGetProperty("year", out _));
        Assert.True(errors.TryGetProperty("copies", out _));
        AssertNoInternals(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Post_WrongJsonType_Returns400()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();
        using var content = new StringContent(
            """
            {"isbn":"9786170000101","title":"Кобзар","author":"Тарас Шевченко","year":"тисяча","copies":1}
            """,
            Encoding.UTF8,
            "application/json");

        HttpResponseMessage response = await client.PostAsync("/api/books", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertNoInternals(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Post_EmptyBody_Returns400()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();
        using var content = new StringContent("", Encoding.UTF8, "application/json");

        HttpResponseMessage response = await client.PostAsync("/api/books", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertNoInternals(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Put_ValidBook_Returns200_AndKeepsIdAndIssueState()
    {
        await using var factory = new ApiFactory();
        using IServiceScope scope = factory.Services.CreateScope();
        ILibraryStore store = scope.ServiceProvider.GetRequiredService<ILibraryStore>();
        BookCopy issued = BookCopy.Create("issued-edit", "9786170000777", "Стара назва", 2001, "Автор");
        issued.Issue();
        store.AddCopy(issued);
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PutAsJsonAsync("/api/books/issued-edit", new
        {
            isbn = "9786170000777",
            title = "Нова назва",
            author = "Новий автор",
            year = 2002,
            copies = 1
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        BookDto? book = await response.Content.ReadFromJsonAsync<BookDto>();
        Assert.NotNull(book);
        Assert.Equal("issued-edit", book.Id);
        Assert.Equal("Нова назва", book.Title);
        Assert.True(book.IsIssued);
    }

    [Fact]
    public async Task Put_MissingBook_Returns404()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PutAsJsonAsync("/api/books/missing-book", new
        {
            isbn = "9786170000101",
            title = "Кобзар",
            author = "Тарас Шевченко",
            year = 1840,
            copies = 1
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_EmptyTitle_Returns400()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/books", ValidBody("put-1"));

        HttpResponseMessage response = await client.PutAsJsonAsync("/api/books/put-1", new
        {
            isbn = "9786170000101",
            title = "",
            author = "Тарас Шевченко",
            year = 1840,
            copies = 1
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        JsonElement body = await ReadJson(response);
        Assert.True(body.GetProperty("errors").TryGetProperty("title", out _));
    }

    [Fact]
    public async Task Delete_ExistingBook_Returns204_ThenGetReturns404()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/books", ValidBody("delete-1"));

        HttpResponseMessage deleted = await client.DeleteAsync("/api/books/delete-1");
        HttpResponseMessage fetched = await client.GetAsync("/api/books/delete-1");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, fetched.StatusCode);
    }

    [Fact]
    public async Task Get_PagingAndSearch_ReturnPagedShape()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();
        // Різні книги мають різні ISBN: з лабораторної №11 ISBN унікальний у таблиці Books.
        await client.PostAsJsonAsync("/api/books", ValidBody("page-1", "Альфа", "Іван Франко", "9786170001001"));
        await client.PostAsJsonAsync("/api/books", ValidBody("page-2", "Бета", "Леся Українка", "9786170001002"));
        await client.PostAsJsonAsync("/api/books", ValidBody("page-3", "Гамма", "Іван Франко", "9786170001003"));

        HttpResponseMessage page = await client.GetAsync("/api/books?page=1&pageSize=2");
        JsonElement paged = await ReadJson(page);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal(3, paged.GetProperty("total").GetInt32());
        Assert.Equal(2, paged.GetProperty("items").GetArrayLength());

        HttpResponseMessage byAuthor = await client.GetAsync("/api/books?author=Франко");
        BookDto[]? authorBooks = await byAuthor.Content.ReadFromJsonAsync<BookDto[]>();
        Assert.Equal(HttpStatusCode.OK, byAuthor.StatusCode);
        Assert.NotNull(authorBooks);
        Assert.Equal(2, authorBooks.Length);
        Assert.All(authorBooks, book => Assert.Contains("Франко", book.Author));

        HttpResponseMessage found = await client.GetAsync("/api/books?search=Бета");
        JsonElement search = await ReadJson(found);
        Assert.Equal(1, search.GetProperty("total").GetInt32());
        Assert.Equal("Бета", search.GetProperty("items")[0].GetProperty("title").GetString());

        HttpResponseMessage invalid = await client.GetAsync("/api/books?page=0");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Post_DuplicateId_Returns409()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/books", ValidBody("same-id"));

        HttpResponseMessage conflict = await client.PostAsJsonAsync("/api/books", ValidBody("same-id", "Інша"));

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        AssertProblem(conflict);
        string body = await conflict.Content.ReadAsStringAsync();
        Assert.Contains("уже існує", body);
        AssertNoInternals(body);
    }

    [Fact]
    public async Task Delete_IssuedCopy_Returns409()
    {
        await using var factory = new ApiFactory();
        using IServiceScope scope = factory.Services.CreateScope();
        ILibraryStore store = scope.ServiceProvider.GetRequiredService<ILibraryStore>();
        BookCopy copy = BookCopy.Create("issued-1", "9786170000666", "На руках", 2010, "Автор");
        copy.Issue();
        store.AddCopy(copy);
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.DeleteAsync("/api/books/issued-1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.NotNull(store.GetCopyById("issued-1"));
        AssertNoInternals(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OpenApiAndScalar_AreAvailableInDevelopment_AndHiddenInProduction()
    {
        await using var development = new ApiFactory();
        HttpClient devClient = development.CreateClient();
        HttpResponseMessage openApi = await devClient.GetAsync("/openapi/v1.json");
        HttpResponseMessage scalar = await devClient.GetAsync("/scalar/v1");
        string document = await openApi.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, openApi.StatusCode);
        Assert.Equal(HttpStatusCode.OK, scalar.StatusCode);
        Assert.Contains("/api/books", document);
        Assert.Contains("/api/v1/books", document);
        Assert.Contains("pageSize", document);
        Assert.Contains("search", document);

        await using var production = new ApiFactory().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production"));
        HttpClient prodClient = production.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await prodClient.GetAsync("/openapi/v1.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await prodClient.GetAsync("/scalar/v1")).StatusCode);
    }

    [Fact]
    public async Task Post_TwoCopiesWithSameIsbn_BothStayUntilEachIsDeleted()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage first = await client.PostAsJsonAsync(
            "/api/books",
            ValidBody("copy-a", "Кобзар", "Тарас Шевченко", "9786170002222"));
        HttpResponseMessage second = await client.PostAsJsonAsync(
            "/api/books",
            ValidBody("copy-b", "Кобзар", "Тарас Шевченко", "9786170002222"));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        BookDto? left = await (await client.GetAsync("/api/books/copy-a")).Content.ReadFromJsonAsync<BookDto>();
        BookDto? right = await (await client.GetAsync("/api/books/copy-b")).Content.ReadFromJsonAsync<BookDto>();
        Assert.NotNull(left);
        Assert.NotNull(right);
        Assert.Equal(2, left.Copies);
        Assert.Equal(2, right.Copies);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/books/copy-a")).StatusCode);

        HttpResponseMessage after = await client.GetAsync("/api/books/copy-b");
        BookDto? remaining = await after.Content.ReadFromJsonAsync<BookDto>();
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        Assert.NotNull(remaining);
        Assert.Equal("copy-b", remaining.Id);
        Assert.Equal(1, remaining.Copies);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/books/copy-a")).StatusCode);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/health");
        JsonElement body = await ReadJson(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ok", body.GetProperty("status").GetString());
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PostV1_Returns201_AndOldRouteStillWorks()
    {
        await using var factory = new ApiFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage versioned = await client.PostAsJsonAsync(
            "/api/v1/books",
            ValidBody("v1-copy", isbn: "9786170003333"));

        Assert.Equal(HttpStatusCode.Created, versioned.StatusCode);
        Assert.Equal("application/json", versioned.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(versioned.Headers.Location);
        Assert.Contains("/api/v1/books/v1-copy", versioned.Headers.Location.OriginalString, StringComparison.Ordinal);

        JsonElement created = await ReadJson(versioned);
        Assert.True(created.TryGetProperty("isIssued", out JsonElement issued));
        Assert.False(issued.GetBoolean());
        Assert.False(created.TryGetProperty("IsIssued", out _));

        HttpResponseMessage legacy = await client.GetAsync("/api/books/v1-copy");
        Assert.Equal(HttpStatusCode.OK, legacy.StatusCode);

        HttpResponseMessage again = await client.PostAsJsonAsync(
            "/api/books",
            ValidBody("v1-copy", isbn: "9786170003333"));
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        AssertProblem(again);
    }

    [Fact]
    public async Task ProductionConflict_OmitsStackTrace()
    {
        await using var factory = new ApiFactory().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production"));
        using IServiceScope scope = factory.Services.CreateScope();
        AppDbContext database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        database.Database.Migrate();
        ILibraryStore store = scope.ServiceProvider.GetRequiredService<ILibraryStore>();
        BookCopy copy = BookCopy.Create("prod-issued", "9786170000555", "На руках", 2011, "Автор");
        copy.Issue();
        store.AddCopy(copy);
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.DeleteAsync("/api/v1/books/prod-issued");
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        AssertProblem(response);
        Assert.DoesNotContain("stackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("exception", body, StringComparison.OrdinalIgnoreCase);
        AssertNoInternals(body);
    }

    [Fact]
    public void DomainInvalidRequest_MapsTo400_AndConflictMapsTo409()
    {
        Assert.Equal(
            StatusCodes.Status400BadRequest,
            Api.Errors.ApiProblems.StatusCode(
                new Core.Exceptions.DomainException("Запис 1: ISBN", Core.Exceptions.DomainErrorKind.InvalidRequest)));
        Assert.Equal(
            StatusCodes.Status409Conflict,
            Api.Errors.ApiProblems.StatusCode(
                new Core.Exceptions.DomainException("Примірник уже існує.")));
    }

    private static object ValidBody(
        string id,
        string title = "Кобзар",
        string author = "Тарас Шевченко",
        string isbn = "9786170000101") => new
        {
            id,
            isbn,
            title,
            author,
            year = 1840,
            copies = 1
        };

    private static async Task<JsonElement> ReadJson(HttpResponseMessage response)
    {
        await using Stream stream = await response.Content.ReadAsStreamAsync();
        using JsonDocument document = await JsonDocument.ParseAsync(stream);
        return document.RootElement.Clone();
    }

    private static void AssertProblem(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private static void AssertNoInternals(string body)
    {
        Assert.DoesNotContain("at Api.", body, StringComparison.Ordinal);
        Assert.DoesNotContain("at Core.", body, StringComparison.Ordinal);
        Assert.DoesNotContain("stack", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"C:\", body, StringComparison.OrdinalIgnoreCase);
    }
}
