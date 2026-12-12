using Microsoft.Extensions.Options;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Storage;

namespace Vibra.Modules.Catalog.Infrastructure.Storage;

/// <summary>
/// Construye las URL <c>covers/{CoverKey}/{width}.jpg</c> y <c>artists/{ImageKey}/{width}.jpg</c> (decisión 003).
/// </summary>
internal sealed class ImageUrlBuilder : IImageUrlBuilder
{
    private readonly IOptions<ImageSettings> _settings;

    public ImageUrlBuilder(IOptions<ImageSettings> settings)
    {
        _settings = settings;
    }

    public IReadOnlyList<CoverImage>? Cover(Guid? coverKey) => Build("covers", coverKey);

    public IReadOnlyList<CoverImage>? Artist(Guid? imageKey) => Build("artists", imageKey);

    private IReadOnlyList<CoverImage>? Build(string folder, Guid? objectKey)
    {
        var settings = _settings.Value;

        if (objectKey is not { } key || string.IsNullOrEmpty(settings.BaseUrl))
            return null;

        var root = settings.BaseUrl.TrimEnd('/');

        return
        [
            .. settings.Widths.Select(width =>
                new CoverImage(width, new Uri($"{root}/{folder}/{key}/{width}.jpg"))),
        ];
    }
}
