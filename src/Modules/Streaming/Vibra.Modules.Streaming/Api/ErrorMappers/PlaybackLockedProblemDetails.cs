using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace Vibra.Modules.Streaming.Api.ErrorMappers;

/// <summary>Problem Details del 403 de reproducción: el usuario no tiene derecho a la pista completa.</summary>
public sealed class PlaybackLockedProblemDetails : ProblemDetails
{
    /// <summary>
    /// URL firmada de corta duración de la vista previa de 30 s. Se omite si la pista no tiene una.
    /// </summary>
    [JsonPropertyName("previewUrl")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Uri? PreviewUrl { get; set; }
}
