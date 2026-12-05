using Vibra.Modules.Streaming.Application.Contracts;

namespace Vibra.Modules.Streaming.Application.Storage;

/// <summary>Firma las URL de la CDN. Los bytes de audio nunca pasan por la API.</summary>
internal interface IStreamUrlSigner
{
    /// <summary>URL firmada para <c>tracks/{fileKey}.flac</c>, válida hasta el instante devuelto.</summary>
    SignedUrl SignFullTrack(Guid fileKey);

    /// <summary>URL firmada para <c>previews/{fileKey}.m4a</c>, válida hasta el instante devuelto.</summary>
    SignedUrl SignPreview(Guid fileKey);
}
