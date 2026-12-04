using Vibra.Modules.Billing.Api.Controllers;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.ErrorMappers;

/// <summary>Mapeador de errores de <see cref="PlansController"/>.</summary>
public interface IPlanErrorMapper : IErrorHttpMapper<BillingModuleError>;
