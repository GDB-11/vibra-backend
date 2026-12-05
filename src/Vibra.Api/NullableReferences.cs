using Microsoft.OpenApi;

namespace Vibra.Api;

/// <summary>
/// Reescribe las propiedades <c>oneOf: [null, $ref]</c> del documento OpenAPI.
/// swift-openapi-generator no admite la rama <c>null</c> y omite la propiedad entera, así que se deja
/// la referencia sola y se declara anulable el esquema referenciado.
/// </summary>
/// <remarks>
/// La anulabilidad queda en el esquema compartido: afecta a todas las referencias a él.
/// </remarks>
internal static class NullableReferences
{
    public static void Rewrite(OpenApiDocument document)
    {
        if (document.Components?.Schemas is not { } schemas)
            return;

        foreach (var schema in schemas.Values)
        {
            if (schema.Properties is not { } properties)
                continue;

            foreach (var (name, property) in properties.ToList())
            {
                if (property.OneOf is not [OpenApiSchema { Type: JsonSchemaType.Null }, OpenApiSchemaReference reference]
                    || reference.Reference.Id is not { } id
                    || schemas[id] is not OpenApiSchema target)
                    continue;

                target.Type |= JsonSchemaType.Null;
                properties[name] = reference;
            }
        }
    }
}
