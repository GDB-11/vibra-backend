using Microsoft.OpenApi;

namespace Vibra.Api;

/// <summary>
/// Declara <c>type: string</c> en los esquemas de enumeración que solo tienen valores de texto.
/// Sin <c>type</c>, swift-openapi-generator no genera el enum y entrega un valor libre.
/// </summary>
internal static class EnumTypes
{
    public static void Declare(OpenApiDocument document)
    {
        if (document.Components?.Schemas is not { } schemas)
            return;

        foreach (var schema in schemas.Values)
        {
            if (schema is OpenApiSchema { Type: null, Enum: { Count: > 0 } values } target
                && values.All(value => value?.GetValueKind() == System.Text.Json.JsonValueKind.String))
                target.Type = JsonSchemaType.String;
        }
    }
}
