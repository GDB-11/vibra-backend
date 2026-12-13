using BindSharp;
using Vibra.Modules.Library.Application.Contracts;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Application.Services;

/// <summary>Pistas de las listas del usuario.</summary>
public interface IPlaylistTrackService
{
    /// <summary>Una página de las entradas, en el orden de la lista. Omite las pistas que ya no se ven.</summary>
    Task<Result<Page<PlaylistEntryResponse>, LibraryModuleError>> ListAsync(
        Guid userCode, Guid playlistCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Añade una pista visible al final. La misma pista puede repetirse.</summary>
    Task<Result<PlaylistEntryResponse, LibraryModuleError>> AddAsync(
        Guid userCode, Guid playlistCode, AddPlaylistTrackRequest request, CancellationToken cancellationToken);

    Task<Result<Unit, LibraryModuleError>> MoveAsync(
        Guid userCode,
        Guid playlistCode,
        Guid entryCode,
        MovePlaylistTrackRequest request,
        CancellationToken cancellationToken);

    Task<Result<Unit, LibraryModuleError>> RemoveAsync(
        Guid userCode, Guid playlistCode, Guid entryCode, CancellationToken cancellationToken);
}
