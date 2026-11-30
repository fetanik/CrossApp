using System.Text.Json;
using Api.Contracts;
using FluentValidation;
using FluentValidation.Results;

namespace Api.Validation;

public sealed class SaveBookValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        SaveBookRequest? request = context.Arguments.OfType<SaveBookRequest>().FirstOrDefault();

        if (request is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["body"] = ["Тіло запиту відсутнє або має неприпустимий формат."]
            });
        }

        IValidator<SaveBookRequest> validator = context.HttpContext.RequestServices
            .GetRequiredService<IValidator<SaveBookRequest>>();

        ValidationResult result = await validator.ValidateAsync(
            request,
            context.HttpContext.RequestAborted);

        if (!result.IsValid)
        {
            Dictionary<string, string[]> errors = result.Errors
                .GroupBy(error => ToCamelCase(error.PropertyName))
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            return TypedResults.ValidationProblem(errors);
        }

        return await next(context);
    }

    private static string ToCamelCase(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return "body";
        }

        return JsonNamingPolicy.CamelCase.ConvertName(propertyName);
    }
}
