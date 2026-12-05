using Vibra.Shared.Domain;

namespace Vibra.Modules.Billing.Api.Validators;

/// <summary>Reglas de entrada de Billing.</summary>
internal static class InputRules
{
    public const int MaxProductIdLength = 255;
    public const int MaxTransactionIdLength = 64;

    // Ninguna transacción es anterior; descarta fechas sin sentido.
    private const int MinYear = 2000;

    /// <summary>Identificador de la tienda: letras y dígitos ASCII, punto, guion y guion bajo.</summary>
    public static IEnumerable<FieldError> StoreIdentifier(string? value, string field, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return Error(field, "El identificador es obligatorio.");

        if (value.Length > maxLength)
            return Error(field, $"El identificador no puede superar los {maxLength} caracteres.");

        return value.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-')
            ? []
            : Error(field, "El identificador contiene caracteres no permitidos.");
    }

    /// <summary>Fecha opcional en UTC. Si es obligatoria depende del producto y lo decide el servicio.</summary>
    public static IEnumerable<FieldError> UtcDate(DateTimeOffset? value, string field)
    {
        if (value is not { } date)
            return [];

        if (date.Offset != TimeSpan.Zero)
            return Error(field, "La fecha debe estar en UTC.");

        return date.Year < MinYear ? Error(field, "La fecha no es válida.") : [];
    }

    private static FieldError[] Error(string field, string message) => [new(field, message)];
}
