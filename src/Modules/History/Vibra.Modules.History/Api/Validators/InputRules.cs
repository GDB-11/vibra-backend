using Vibra.Shared.Domain;

namespace Vibra.Modules.History.Api.Validators;

/// <summary>Reglas de entrada de History.</summary>
internal static class InputRules
{
    // Un día: descarta valores sin sentido sin limitar pistas largas.
    public const int MaxPlayedMs = 86_400_000;

    public static IEnumerable<FieldError> TrackId(Guid? value) =>
        value is null || value == Guid.Empty ? Error("trackId", "La pista es obligatoria.") : [];

    public static IEnumerable<FieldError> PlayedMs(int? value) =>
        value switch
        {
            null => Error("playedMs", "El tiempo escuchado es obligatorio."),
            < 0 => Error("playedMs", "El tiempo escuchado no puede ser negativo."),
            > MaxPlayedMs => Error("playedMs", "El tiempo escuchado no puede superar un día."),
            _ => [],
        };

    private static FieldError[] Error(string field, string message) => [new(field, message)];
}
