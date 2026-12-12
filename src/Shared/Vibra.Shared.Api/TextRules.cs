using System.Text;

namespace Vibra.Shared.Api;

/// <summary>Clasificación de caracteres para validar el texto que escriben las personas.</summary>
public static class TextRules
{
    // Controles, saltos de línea, cambios de dirección y espacios de ancho cero. Se permiten
    // U+200C y U+200D, que usan algunos emojis y sistemas de escritura.
    public static bool IsForbidden(Rune rune) =>
        Rune.IsControl(rune)
        || rune.Value is 0x00AD or 0x061C or 0x180E or 0x200B or 0x200E or 0x200F
            or (>= 0x2028 and <= 0x202E) or (>= 0x2060 and <= 0x206F) or 0xFEFF;

    public static bool IsVisible(Rune rune) =>
        // Estos cuentan como letra o símbolo, pero se ven en blanco.
        rune.Value is not (0x115F or 0x1160 or 0x2800 or 0x3164 or 0xFFA0)
        && (Rune.IsLetter(rune) || Rune.IsNumber(rune) || Rune.IsPunctuation(rune) || Rune.IsSymbol(rune));
}
