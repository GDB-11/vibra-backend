using Vibra.Modules.Streaming.Api.Controllers;
using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Streaming.Api.ErrorMappers;

/// <summary>Mapeador de errores de <see cref="StreamController"/>.</summary>
public interface IStreamErrorMapper : IErrorHttpMapper<StreamingModuleError>;
