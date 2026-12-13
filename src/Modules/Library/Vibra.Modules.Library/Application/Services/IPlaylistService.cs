using BindSharp;
using Vibra.Modules.Library.Application.Contracts;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Application.Services;

/// <summary>Listas del usuario. La de otro usuario se trata como inexistente.</summary>
public interface IPlaylistService
{
    /// <summary>Una página de las listas, de la más nueva a la más antigua.</summary>
    Task<Result<Page<PlaylistResponse>, LibraryModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken);

    Task<Result<PlaylistResponse, LibraryModuleError>> GetAsync(
        Guid userCode, Guid playlistCode, CancellationToken cancellationToken);

    Task<Result<PlaylistResponse, LibraryModuleError>> CreateAsync(
        Guid userCode, CreatePlaylistRequest request, CancellationToken cancellationToken);

    Task<Result<PlaylistResponse, LibraryModuleError>> RenameAsync(
        Guid userCode, Guid playlistCode, RenamePlaylistRequest request, CancellationToken cancellationToken);

    Task<Result<Unit, LibraryModuleError>> DeleteAsync(
        Guid userCode, Guid playlistCode, CancellationToken cancellationToken);
}
