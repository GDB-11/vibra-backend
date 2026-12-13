using Vibra.Modules.History.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.History.Api.ErrorMappers;

/// <summary>Errores HTTP de <c>HistoryController</c>.</summary>
public interface IHistoryErrorMapper : IErrorHttpMapper<HistoryModuleError>;
