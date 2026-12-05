using Microsoft.AspNetCore.Mvc.Filters;
using Vibra.Shared.Domain;

namespace Vibra.Shared.Api;

/// <summary>
/// Exige la cabecera <c>Idempotency-Key</c>, una sola vez y con forma de UUID. Se ejecuta después de
/// la autorización y antes del enlace de modelos.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequiresIdempotencyKeyAttribute : Attribute, IResourceFilter
{
    /// <summary>Nombre de la cabecera.</summary>
    public const string HeaderName = "Idempotency-Key";

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var values = context.HttpContext.Request.Headers[HeaderName];

        if (values.Count == 1 && Guid.TryParseExact(values[0], "D", out _))
            return;

        var message = values.Count == 0 ? "La cabecera es obligatoria." : "La cabecera debe ser un único UUID.";

        context.Result = Problems.Validation([new FieldError(HeaderName, message)])
            .ToActionResult(context.HttpContext);
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
