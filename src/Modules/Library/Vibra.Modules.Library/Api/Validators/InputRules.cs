using System.Text;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Api.Validators;

/// <summary>Reglas de entrada de Library.</summary>
internal static class InputRules
{
    public const int MaxPlaylistNameLength = 100;

    /// <summary>Nombre de una lista. Admite cualquier idioma y emojis, pero no texto invisible o engañoso.</summary>
    public static IEnumerable<FieldError> PlaylistName(string? value)
    {
        const string field = "name";
        var name = value?.Trim();

        if (string.IsNullOrEmpty(name))
            return Error(field, "El nombre es obligatorio.");

        if (name.Length > MaxPlaylistNameLength)
            return Error(field, $"El nombre no puede superar los {MaxPlaylistNameLength} caracteres.");

        var runes = name.EnumerateRunes().ToList();

        if (runes.Any(TextRules.IsForbidden))
            return Error(field, "El nombre contiene caracteres no permitidos.");

        return runes.Any(TextRules.IsVisible) ? [] : Error(field, "El nombre debe incluir al menos un carácter visible.");
    }

    public static IEnumerable<FieldError> TrackId(Guid? value) =>
        value is null || value == Guid.Empty ? Error("trackId", "La pista es obligatoria.") : [];

    public static IEnumerable<FieldError> Position(int? value) =>
        value switch
        {
            null => Error("position", "La posición es obligatoria."),
            < 0 => Error("position", "La posición no puede ser negativa."),
            _ => [],
        };

    private static FieldError[] Error(string field, string message) => [new(field, message)];
}
