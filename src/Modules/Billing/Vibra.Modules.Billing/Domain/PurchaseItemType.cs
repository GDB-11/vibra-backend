using System.Text.Json.Serialization;

namespace Vibra.Modules.Billing.Domain;

/// <summary>Qué se compró: una pista o un álbum.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PurchaseItemType>))]
public enum PurchaseItemType
{
    /// <summary>Una pista.</summary>
    Track,

    /// <summary>Un álbum.</summary>
    Album,
}
