using Vibra.Modules.Streaming.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Streaming.Api.ErrorMappers;

/// <summary>Traduce los errores de los trabajos de ingesta a Problem Details.</summary>
public interface IIngestErrorMapper : IErrorHttpMapper<StreamingModuleError>;
