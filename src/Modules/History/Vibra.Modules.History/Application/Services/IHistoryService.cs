using BindSharp;
using Vibra.Modules.History.Application.Contracts;
using Vibra.Modules.History.Application.Errors;
using Vibra.Shared.Domain;

namespace Vibra.Modules.History.Application.Services;

/// <summary>Historial de reproducciones del usuario.</summary>
public interface IHistoryService
{
    /// <summary>
    /// Registra una reproducción de una pista visible. No exige derechos: la vista previa también cuenta.
    /// </summary>
    Task<Result<Unit, HistoryModuleError>> RecordAsync(
        Guid userCode, RecordPlayRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Una página de las reproducciones, de la más reciente a la más antigua. Omite las de pistas que
    /// ya no se ven.
    /// </summary>
    Task<Result<Page<PlayEventResponse>, HistoryModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken);
}
