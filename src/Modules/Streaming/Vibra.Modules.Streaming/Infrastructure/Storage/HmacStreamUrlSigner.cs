using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Modules.Streaming.Application.Storage;

namespace Vibra.Modules.Streaming.Infrastructure.Storage;

/// <summary>
/// Firma <c>{CdnBaseUrl}/{ruta}?exp={segundos Unix}&amp;sig={firma}</c>, donde la firma es
/// base64url(HMAC-SHA256(clave, "{ruta}\n{exp}")) y la ruta es <c>tracks/{FileKey}.flac</c> o
/// <c>previews/{FileKey}.m4a</c>. El Worker de la CDN recalcula la firma.
/// </summary>
internal sealed class HmacStreamUrlSigner : IStreamUrlSigner
{
    private readonly StreamingSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly byte[] _key;

    public HmacStreamUrlSigner(IOptions<StreamingSettings> settings, TimeProvider timeProvider)
    {
        _settings = settings.Value;
        _timeProvider = timeProvider;
        _key = Encoding.UTF8.GetBytes(_settings.SigningKey);
    }

    public SignedUrl SignFullTrack(Guid fileKey) => Sign($"tracks/{fileKey:D}.flac");

    public SignedUrl SignPreview(Guid fileKey) => Sign($"previews/{fileKey:D}.m4a");

    private SignedUrl Sign(string path)
    {
        // La firma cubre segundos enteros: el instante devuelto es el mismo que valida la CDN.
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(
            _timeProvider.GetUtcNow().Add(_settings.UrlLifetime).ToUnixTimeSeconds());
        var expiry = expiresAt.ToUnixTimeSeconds();

        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes($"{path}\n{expiry}"));
        var signature = Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        var baseUrl = _settings.CdnBaseUrl.TrimEnd('/');

        return new SignedUrl(new Uri($"{baseUrl}/{path}?exp={expiry}&sig={signature}"), expiresAt);
    }
}
