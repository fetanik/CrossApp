using System.Net;
using System.Text.Json;
using Web.Contracts;

namespace Web.Services;

public sealed class BooksApiClient(HttpClient http)
{
    private const string BooksPath = "api/v1/books";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<List<BookModel>> ListAsync(
        string? author = null,
        CancellationToken ct = default)
    {
        string url = BooksPath;

        if (!string.IsNullOrWhiteSpace(author))
        {
            url += $"?author={Uri.EscapeDataString(author)}";
        }

        return await http.GetFromJsonAsync<List<BookModel>>(
            url,
            JsonOptions,
            ct) ?? [];
    }

    public async Task<BookModel?> FindAsync(
        string id,
        CancellationToken ct = default)
    {
        using var response = await http.GetAsync(
            $"{BooksPath}/{Uri.EscapeDataString(id)}",
            ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<BookModel>(JsonOptions, ct);
    }

    public Task<ApiResult> CreateAsync(
        BookFormModel model,
        CancellationToken ct = default)
    {
        return SendAsync(HttpMethod.Post, BooksPath, model, ct);
    }

    public Task<ApiResult> UpdateAsync(
        string id,
        BookFormModel model,
        CancellationToken ct = default)
    {
        return SendAsync(
            HttpMethod.Put,
            $"{BooksPath}/{Uri.EscapeDataString(id)}",
            model,
            ct);
    }

    public async Task<ApiResult> DeleteAsync(
        string id,
        CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync(
                $"{BooksPath}/{Uri.EscapeDataString(id)}",
                ct);

            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }

            return await ToErrorAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "API недоступний.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ApiResult(false, "Час очікування відповіді API вичерпано.");
        }
    }

    private async Task<ApiResult> SendAsync(
        HttpMethod method,
        string url,
        BookFormModel model,
        CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(model, options: JsonOptions)
            };

            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }

            return await ToErrorAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(
                false,
                "API недоступний. Перевірте, чи запущено сервер API.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ApiResult(false, "Сервер не відповів вчасно.");
        }
    }

    private static async Task<ApiResult> ToErrorAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new ApiResult(false, "Книгу не знайдено.");
        }

        ProblemResponse? problem = await ReadProblemAsync(response, ct);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return new ApiResult(
                false,
                problem?.Title ?? "Дані не пройшли перевірку.",
                problem?.Errors);
        }

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return new ApiResult(
                false,
                problem?.Detail ?? problem?.Title ?? "Виник конфлікт даних.",
                problem?.Errors);
        }

        return new ApiResult(
            false,
            problem?.Detail ?? $"Сервер повернув помилку {(int)response.StatusCode}.");
    }

    private static async Task<ProblemResponse?> ReadProblemAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        string json = await response.Content.ReadAsStringAsync(ct);

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ProblemResponse>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
