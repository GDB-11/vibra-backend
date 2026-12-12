namespace Vibra.Modules.Catalog.Infrastructure.Sql;

/// <summary>
/// Fragmentos comunes de la búsqueda. <c>column</c> es siempre un identificador escrito en el código;
/// el texto buscado viaja en el parámetro <c>@Query</c>.
/// </summary>
internal static class SearchSql
{
    // Sin tildes y con los comodines de LIKE escapados.
    private const string Pattern =
        """replace(replace(replace(catalog.immutable_unaccent(@Query), '\', '\\'), '%', '\%'), '_', '\_')""";

    /// <summary>
    /// Coincidencia parcial (índice de trigramas) o de todas las palabras en cualquier orden (índice de texto
    /// completo). La expresión sobre la columna es la de los índices.
    /// </summary>
    public static string Matches(string column) =>
        $"""
         (catalog.immutable_unaccent({column}) ILIKE '%' || {Pattern} || '%'
          OR to_tsvector('simple', catalog.immutable_unaccent({column}))
             @@ plainto_tsquery('simple', catalog.immutable_unaccent(@Query)))
         """;

    /// <summary>Orden de relevancia: 0 igual, 1 empieza por el texto, 2 el resto.</summary>
    public static string Rank(string column) =>
        $"""
         CASE WHEN catalog.immutable_unaccent({column}) ILIKE {Pattern} THEN 0
              WHEN catalog.immutable_unaccent({column}) ILIKE {Pattern} || '%' THEN 1
              ELSE 2 END
         """;
}
