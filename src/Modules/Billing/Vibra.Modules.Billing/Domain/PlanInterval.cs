using System.Text.Json.Serialization;

namespace Vibra.Modules.Billing.Domain;

/// <summary>Cada cuánto se renueva un plan. Identifica al plan (decisión 018).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PlanInterval>))]
public enum PlanInterval
{
    /// <summary>Mensual.</summary>
    Monthly,

    /// <summary>Anual.</summary>
    Annual,
}
