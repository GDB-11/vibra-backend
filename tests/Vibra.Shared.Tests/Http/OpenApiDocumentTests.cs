using System.Text.Json;

namespace Vibra.Shared.Tests.Http;

public sealed class OpenApiDocumentTests : IClassFixture<ProbeApiFactory>
{
    private readonly ProbeApiFactory _factory;

    public OpenApiDocumentTests(ProbeApiFactory factory)
    {
        _factory = factory;
    }

    // El cliente Swift se genera de este documento: un entero no puede ser también un texto.
    [Fact]
    public async Task Numbers_have_a_single_type()
    {
        using var client = _factory.CreateClient();

        var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json")).RootElement;
        var types = TypeLists(document).ToList();

        Assert.NotEmpty(types);
        Assert.DoesNotContain(
            types, list => list.Contains("string") && (list.Contains("integer") || list.Contains("number")));
    }

    // El generador de Swift omite una propiedad declarada como oneOf con una rama null.
    [Fact]
    public async Task Nullable_objects_are_declared_on_the_referenced_schema()
    {
        using var client = _factory.CreateClient();

        var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json")).RootElement;
        var schemas = document.GetProperty("components").GetProperty("schemas");
        var subscription = schemas.GetProperty("EntitlementsResponse").GetProperty("properties")
            .GetProperty("subscription");
        var types = schemas.GetProperty("SubscriptionResponse").GetProperty("type").EnumerateArray()
            .Select(item => item.GetString())
            .Order();

        Assert.Equal("#/components/schemas/SubscriptionResponse", subscription.GetProperty("$ref").GetString());
        Assert.Equal(["null", "object"], types);
        Assert.False(HasNullOnlySchema(document));
    }

    // Sin `type: string`, el generador de Swift entrega los enums como valores libres.
    [Fact]
    public async Task String_enums_declare_their_type()
    {
        using var client = _factory.CreateClient();

        var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json")).RootElement;
        var enums = document.GetProperty("components").GetProperty("schemas").EnumerateObject()
            .Where(schema => schema.Value.TryGetProperty("enum", out _))
            .ToList();

        Assert.NotEmpty(enums);
        Assert.All(enums, schema => Assert.Equal("string", schema.Value.GetProperty("type").GetString()));
    }

    private static bool HasNullOnlySchema(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Array => element.EnumerateArray().Any(HasNullOnlySchema),
        JsonValueKind.Object => element.EnumerateObject().Any(property =>
            property is { Name: "type", Value.ValueKind: JsonValueKind.String }
                && property.Value.GetString() == "null"
            || HasNullOnlySchema(property.Value)),
        _ => false,
    };

    private static IEnumerable<List<string?>> TypeLists(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
            return element.EnumerateArray().SelectMany(TypeLists);

        if (element.ValueKind != JsonValueKind.Object)
            return [];

        return element.EnumerateObject().SelectMany(property =>
            property is { Name: "type", Value.ValueKind: JsonValueKind.Array }
                ? [property.Value.EnumerateArray().Select(item => item.GetString()).ToList()]
                : TypeLists(property.Value));
    }
}
