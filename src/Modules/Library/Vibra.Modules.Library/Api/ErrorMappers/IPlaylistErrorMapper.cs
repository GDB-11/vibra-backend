using Vibra.Modules.Library.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Library.Api.ErrorMappers;

/// <summary>Errores HTTP de <c>PlaylistsController</c>.</summary>
public interface IPlaylistErrorMapper : IErrorHttpMapper<LibraryModuleError>;
