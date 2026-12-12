using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Web.Contracts;

namespace Web.Services;

public sealed class BooksApiClient(HttpClient http)
{
    public async Task<List<BookModel>> ListAsync(
        string? author = null,
        CancellationToken ct = default)
    {
        string url = "api/books";

        if (!string.IsNullOrWhiteSpace(author))
        {
            url += $"?author={Uri.EscapeDataString(author)}";
        }

        return await http.GetFromJsonAsync<List<BookModel>>(
            url, ct) ?? [];
    }

    public async Task<BookModel?> FindAsync(
        string id,
        CancellationToken ct = default)
    {
        using var response = await http.GetAsync(
            $"api/books/{Uri.EscapeDataString(id)}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<BookModel>(ct);
    }

    public Task<ApiResult> CreateAsync(
        BookFormModel model,
        CancellationToken ct = default)
    {
        return SendAsync(
            HttpMethod.Post,
            "api/books",
            model,
            ct);
    }

    public Task<ApiResult> UpdateAsync(
        string id,
        BookFormModel model,
        CancellationToken ct = default)
    {
        return SendAsync(
            HttpMethod.Put,
            $"api/books/{Uri.EscapeDataString(id)}",
            model,
            ct);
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
                Content = JsonContent.Create(model)
            };

            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                return new ApiResult(true);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult(
                    false, "Книгу не знайдено.");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest ||
                response.StatusCode == HttpStatusCode.Conflict)
            {
                ProblemResponse? problem = null;

                try
                {
                    problem = await response.Content
                        .ReadFromJsonAsync<ProblemResponse>(ct);
                }
                catch (JsonException)
                {
                    // Відповідь не містить коректного JSON.
                }
                catch (NotSupportedException)
                {
                    // Формат відповіді не підтримується.
                }

                if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    return new ApiResult(
                        false,
                        problem?.Title ?? "Дані не пройшли перевірку.",
                        problem?.Errors);
                }

                return new ApiResult(
                    false,
                    problem?.Detail ?? problem?.Title ??
                    "Виник конфлікт даних.");
            }

            return new ApiResult(
                false,
                $"Сервер повернув помилку {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(
                false,
                "API недоступний. Перевірте, чи запущено сервер API.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ApiResult(
                false,
                "Сервер не відповів вчасно.");
        }
    }

    public async Task<ApiResult> DeleteAsync(
    string id,
    CancellationToken ct = default)
{
    try
    {
        using var response = await http.DeleteAsync(
            $"api/books/{Uri.EscapeDataString(id)}", ct);

        if (response.IsSuccessStatusCode)
        {
            return new ApiResult(true);
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new ApiResult(false, "Книгу не знайдено.");
        }

        return new ApiResult(
            false,
            $"Помилка видалення: {(int)response.StatusCode}");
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
}