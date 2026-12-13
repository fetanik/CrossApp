using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;

namespace Api.Errors;

public sealed partial class SafeExceptionHandler : IExceptionHandler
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
            LogRejected(exception);
            await ApiProblems.BadRequest(
                "Тіло запиту відсутнє, порожнє або має неприпустимий JSON.")
                .ExecuteAsync(httpContext);
            return true;
        }

        LogUnexpected(exception);
        await ApiProblems.ServerError().ExecuteAsync(httpContext);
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

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Відхилено некоректний HTTP-запит.")]
    private partial void LogRejected(Exception exception);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "Неочікувана помилка під час обробки запиту.")]
    private partial void LogUnexpected(Exception exception);
}
