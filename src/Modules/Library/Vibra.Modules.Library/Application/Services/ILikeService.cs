using BindSharp;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Library.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Application.Services;

/// <summary>Me gusta del usuario. Marcar y quitar son idempotentes.</summary>
public interface ILikeService
{
    /// <summary>Una página de las pistas con me gusta, de la más reciente a la más antigua.</summary>
    Task<Result<Page<TrackResponse>, LibraryModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Marca una pista visible.</summary>
    Task<Result<Unit, LibraryModuleError>> LikeAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken);

    /// <summary>Quita la marca, aunque la pista ya no se vea.</summary>
    Task<Result<Unit, LibraryModuleError>> UnlikeAsync(
        Guid userCode, Guid trackCode, CancellationToken cancellationToken);
}
