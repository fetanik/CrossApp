using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Errors;

public sealed class SafeExceptionHandler : IExceptionHandler
{
    private readonly ILogger<SafeExceptionHandler> _logger;

    public SafeExceptionHandler(ILogger<SafeExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (IsBadRequest(exception))
        {
            _logger.LogInformation(exception, "Відхилено некоректний HTTP-запит.");
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

            await httpContext.Response.WriteAsJsonAsync(
                new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Некоректний запит",
                    Detail = "Тіло запиту відсутнє, порожнє або має неприпустимий JSON.",
                    Type = "https://httpstatuses.com/400"
                },
                cancellationToken);

            return true;
        }

        _logger.LogError(exception, "Неочікувана помилка під час обробки запиту.");
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Внутрішня помилка",
                Detail = "Запит не виконано. Подробиці записано в журнал сервера.",
                Type = "https://httpstatuses.com/500"
            },
            cancellationToken);

        return true;
    }

    private static bool IsBadRequest(Exception exception)
    {
        if (exception is BadHttpRequestException bad &&
            bad.StatusCode == StatusCodes.Status400BadRequest)
        {
            return true;
        }

        return exception is JsonException || exception.InnerException is JsonException;
    }
}
