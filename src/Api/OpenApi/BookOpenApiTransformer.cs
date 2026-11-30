using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Api.OpenApi;

public sealed class BookOpenApiTransformer : IOpenApiOperationTransformer
{
    private static readonly Dictionary<string, string> Descriptions = new(StringComparer.Ordinal)
    {
        ["author"] = "Фільтр за автором: підрядок без урахування регістру. Сам по собі не вмикає пагінацію.",
        ["search"] = "Пошук за назвою, автором або ISBN. Вмикає відповідь { items, total }.",
        ["page"] = "Номер сторінки від 1. Типово 1. Вмикає відповідь { items, total }.",
        ["pageSize"] = "Розмір сторінки від 1 до 100. Типово 20. Вмикає відповідь { items, total }."
    };

    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (operation.Parameters is null)
        {
            return Task.CompletedTask;
        }

        foreach (IOpenApiParameter parameter in operation.Parameters)
        {
            if (parameter is OpenApiParameter concrete &&
                concrete.Name is not null &&
                Descriptions.TryGetValue(concrete.Name, out string? description))
            {
                concrete.Description = description;
            }
        }

        return Task.CompletedTask;
    }
}
