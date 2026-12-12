using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Catalog.Api.Validators;

/// <summary>Parámetros <c>q</c>, <c>limit</c>, <c>type</c> y <c>cursor</c> de la búsqueda.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class SearchQueryAttribute : QueryRulesAttribute
{
    private const string QueryName = "q";
    private const string LimitName = "limit";
    private const string TypeName = "type";
    private const string CursorName = "cursor";
    private const string RequiredMessage = "El texto de búsqueda es obligatorio.";

    protected override bool IsAllowed(string name) => name is QueryName or LimitName or TypeName or CursorName;

    // El cursor depende de "type": se comprueba en CheckRequest.
    protected override string? Check(string name, string value) =>
        name switch
        {
            QueryName => CheckText(value),
            LimitName => CheckLimit(value),
            TypeName => SearchRequest.TryParseType(value, out _) ? null : "El tipo debe ser artist, album o track.",
            _ => null,
        };

    protected override IEnumerable<FieldError> CheckRequest(IQueryCollection query)
    {
        if (!query.ContainsKey(QueryName))
            yield return new FieldError(QueryName, RequiredMessage);

        if (!query.TryGetValue(CursorName, out var cursor) || cursor.Count != 1)
            yield break;

        if (!query.TryGetValue(TypeName, out var type))
            yield return new FieldError(CursorName, "El cursor requiere el parámetro type.");
        else if (SearchRequest.TryParseType(type.ToString(), out var parsed)
                 && !PageCursor.TryDecode(cursor.ToString(), SearchRequest.CursorKindOf(parsed), out _))
            yield return new FieldError(CursorName, "El cursor no es válido.");
    }

    private static string? CheckText(string value)
    {
        var trimmed = value.Trim();

        if (trimmed.Length == 0)
            return RequiredMessage;

        // Antes de normalizar: Normalize lanza una excepción con los puntos de código no válidos.
        if (trimmed.EnumerateRunes().Any(rune => TextRules.IsForbidden(rune) || IsNonCharacter(rune)))
            return "El texto de búsqueda contiene caracteres no permitidos.";

        var text = SearchRequest.Clean(trimmed);

        if (text.Length is < SearchRequest.MinQueryLength or > SearchRequest.MaxQueryLength)
            return $"El texto de búsqueda debe tener entre {SearchRequest.MinQueryLength} y "
                   + $"{SearchRequest.MaxQueryLength} caracteres.";

        return text.EnumerateRunes().Any(TextRules.IsVisible)
            ? null
            : "El texto de búsqueda debe incluir al menos un carácter visible.";
    }

    private static string? CheckLimit(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var limit)
        && limit is >= 1 and <= SearchRequest.MaxLimit
            ? null
            : $"El límite debe ser un número entre 1 y {SearchRequest.MaxLimit}.";

    private static bool IsNonCharacter(Rune rune) =>
        (rune.Value & 0xFFFE) == 0xFFFE || rune.Value is >= 0xFDD0 and <= 0xFDEF;
}
