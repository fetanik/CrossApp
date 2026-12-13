using System.Net;
using System.Text;
using Web.Contracts;
using Web.Services;

namespace Web.Tests;

public class BooksApiClientTests
{
    [Fact]
    public async Task CreateAsync_ReadsProblemDetailsErrors()
    {
        const string body = """
            {
              "type": "https://httpstatuses.com/400",
              "title": "One or more validation errors occurred.",
              "status": 400,
              "errors": {
                "isbn": ["ISBN не може бути порожнім."],
                "title": ["Назва книги не може бути порожньою."]
              }
            }
            """;

        using var handler = new StubHandler(HttpStatusCode.BadRequest, body);
        var client = new BooksApiClient(new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost")
        });

        ApiResult result = await client.CreateAsync(Sample());

        Assert.False(result.Ok);
        Assert.Equal("One or more validation errors occurred.", result.Message);
        Assert.NotNull(result.Errors);
        Assert.Equal("ISBN не може бути порожнім.", result.Errors["isbn"][0]);
        Assert.Equal("Назва книги не може бути порожньою.", result.Errors["title"][0]);
        Assert.EndsWith("/api/v1/books", handler.RequestUri?.AbsolutePath, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DeleteAsync_ReadsConflictDetail()
    {
        const string body = """
            {
              "title": "Конфлікт із правилами бібліотеки",
              "status": 409,
              "detail": "Примірник issued-1 виданий читачеві, тому його не можна видалити."
            }
            """;

        using var handler = new StubHandler(HttpStatusCode.Conflict, body);
        var client = new BooksApiClient(new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost")
        });

        ApiResult result = await client.DeleteAsync("issued-1");

        Assert.False(result.Ok);
        Assert.Contains("виданий читачеві", result.Message, StringComparison.Ordinal);
        Assert.EndsWith("/api/v1/books/issued-1", handler.RequestUri?.AbsolutePath, StringComparison.Ordinal);
    }

    private static BookFormModel Sample() => new()
    {
        Id = "demo",
        Isbn = "9786170000101",
        Title = "Кобзар",
        Author = "Тарас Шевченко",
        Year = 1840,
        Copies = 1
    };

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public StubHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            var response = new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/problem+json")
            };
            return Task.FromResult(response);
        }
    }
}
