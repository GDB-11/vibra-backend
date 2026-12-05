using Vibra.Modules.Billing.Application.Errors;
using Vibra.Shared.Api;

namespace Vibra.Modules.Billing.Api.ErrorMappers;

/// <summary>Errores HTTP de <c>SubscriptionsController</c>.</summary>
public interface ISubscriptionErrorMapper : IErrorHttpMapper<BillingModuleError>;
