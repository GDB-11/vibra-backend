using System.Text.Json.Serialization;

namespace Vibra.Modules.Billing.Domain;

/// <summary>Estado de una suscripción.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SubscriptionStatus>))]
public enum SubscriptionStatus
{
    /// <summary>Vigente: da acceso a todo el catálogo.</summary>
    Active,

    /// <summary>Cancelada y terminada.</summary>
    Canceled,

    /// <summary>Con un pago pendiente.</summary>
    PastDue,

    /// <summary>Caducada: terminó su periodo.</summary>
    Expired,
}
