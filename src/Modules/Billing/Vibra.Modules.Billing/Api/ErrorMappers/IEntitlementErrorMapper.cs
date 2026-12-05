using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.ErrorMappers;

/// <summary>Mapeador de errores del controlador de derechos.</summary>
public interface IEntitlementErrorMapper : IErrorHttpMapper<BillingModuleError>;
