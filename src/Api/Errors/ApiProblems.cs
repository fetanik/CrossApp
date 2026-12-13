using Core.Exceptions;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Errors;

public static class ApiProblems
{
    public static int StatusCode(DomainException exception)
    {
        return exception.Kind == DomainErrorKind.InvalidRequest
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status409Conflict;
    }

    public static ProblemHttpResult NotFound(string detail)
    {
        return TypedResults.Problem(
            title: "Ресурс не знайдено",
            detail: detail,
            statusCode: StatusCodes.Status404NotFound,
            type: "https://httpstatuses.com/404");
    }

    public static ProblemHttpResult Domain(DomainException exception)
    {
        int status = StatusCode(exception);
        bool invalid = status == StatusCodes.Status400BadRequest;

        return TypedResults.Problem(
            title: invalid
                ? "Некоректні дані"
                : "Конфлікт із правилами бібліотеки",
            detail: exception.Message,
            statusCode: status,
            type: $"https://httpstatuses.com/{status}");
    }

    public static ProblemHttpResult BadRequest(string detail)
    {
        return TypedResults.Problem(
            title: "Некоректний запит",
            detail: detail,
            statusCode: StatusCodes.Status400BadRequest,
            type: "https://httpstatuses.com/400");
    }

    public static ProblemHttpResult ServerError()
    {
        return TypedResults.Problem(
            title: "Внутрішня помилка",
            detail: "Запит не виконано. Подробиці записано в журнал сервера.",
            statusCode: StatusCodes.Status500InternalServerError,
            type: "https://httpstatuses.com/500");
    }
}
