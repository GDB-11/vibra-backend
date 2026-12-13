using BindSharp;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Modules.Library.Domain;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Application.Repositories;

/// <summary>Listas de un usuario. Ninguna operación alcanza las de otro.</summary>
internal interface IPlaylistRepository
{
    /// <summary>Las listas, de la más nueva a la más antigua. Devuelve hasta <c>Limit + 1</c>.</summary>
    Task<Result<IReadOnlyList<Playlist>, RepositoryError>> ListAsync(
        long userId, PageRequest page, CancellationToken cancellationToken);

    Task<Result<Playlist?, RepositoryError>> FindAsync(
        long userId, Guid playlistCode, CancellationToken cancellationToken);

    Task<Result<Playlist, RepositoryError>> CreateAsync(
        long userId, string name, CancellationToken cancellationToken);

    /// <summary>La lista ya renombrada, o <c>null</c> si el usuario no la tiene.</summary>
    Task<Result<Playlist?, RepositoryError>> RenameAsync(
        long userId, Guid playlistCode, string name, CancellationToken cancellationToken);

    /// <summary>Borra la lista y sus entradas. <c>false</c> si el usuario no la tiene.</summary>
    Task<Result<bool, RepositoryError>> DeleteAsync(
        long userId, Guid playlistCode, CancellationToken cancellationToken);
}
