using System.Text.Json.Serialization;

namespace Vibra.Modules.Streaming.Domain;

/// <summary>Estado de un trabajo de ingesta (decisión 018).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<IngestJobStatus>))]
public enum IngestJobStatus
{
    /// <summary>Creado; el archivo todavía no está confirmado.</summary>
    AwaitingUpload,

    /// <summary>Subida confirmada; espera al worker.</summary>
    Queued,

    /// <summary>El worker lo está procesando.</summary>
    Processing,

    /// <summary>El audio quedó registrado y la pista está visible.</summary>
    Succeeded,

    /// <summary>El archivo no es válido o se agotaron los reintentos.</summary>
    Failed,
}
