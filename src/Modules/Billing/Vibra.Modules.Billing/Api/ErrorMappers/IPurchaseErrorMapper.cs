using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.ErrorMappers;

/// <summary>Errores HTTP de <c>PurchasesController</c>.</summary>
public interface IPurchaseErrorMapper : IErrorHttpMapper<BillingModuleError>;
