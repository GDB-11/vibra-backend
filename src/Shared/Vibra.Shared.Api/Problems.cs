using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vibra.Shared.Domain;

namespace Vibra.Shared.Api;

/// <summary>Ayudante único para construir Problem Details en los mapeadores de errores.</summary>
public static class Problems
{
    private const string TypePrefix = "urn:vibra:problem:";

    /// <summary>Crea un problema. <paramref name="detail"/> debe ser seguro para el cliente.</summary>
    public static ProblemDetails Create(int status, string type, string title, string detail) =>
        Create<ProblemDetails>(status, type, title, detail);

    /// <summary>Como <see cref="Create"/>, para un problema que añade sus propios campos.</summary>
    public static TProblem Create<TProblem>(int status, string type, string title, string detail)
        where TProblem : ProblemDetails, new() =>
        new()
        {
            Type = TypePrefix + type,
            Title = title,
            Status = status,
            Detail = detail,
        };

    /// <summary>Error 400 con los mensajes agrupados por campo en <c>errors</c>.</summary>
    public static ValidationProblemDetails Validation(IReadOnlyList<FieldError> errors) =>
        new(errors.GroupBy(error => error.Field)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Message).ToArray()))
        {
            Type = TypePrefix + "validation",
            Title = "Solicitud no válida",
            Status = StatusCodes.Status400BadRequest,
            Detail = "Revisa los campos indicados.",
        };

    /// <summary>Error genérico 500 para fallos de acceso a datos y errores no previstos.</summary>
    public static ProblemDetails Unexpected() =>
        Create(
            StatusCodes.Status500InternalServerError,
            "unexpected",
            "Error interno",
            "No se pudo completar la solicitud. Inténtalo de nuevo más tarde.");

    /// <summary>Error 429 para clientes que superan el límite de solicitudes.</summary>
    public static ProblemDetails TooManyRequests() =>
        Create(
            StatusCodes.Status429TooManyRequests,
            "too-many-requests",
            "Demasiadas solicitudes",
            "Has superado el límite de solicitudes. Espera un momento y vuelve a intentarlo.");

    /// <summary>Error 401 para solicitudes sin una identidad válida.</summary>
    public static ProblemDetails Unauthorized() =>
        Create(
            StatusCodes.Status401Unauthorized,
            "unauthorized",
            "No autorizado",
            "Se requiere una sesión válida.");
}
