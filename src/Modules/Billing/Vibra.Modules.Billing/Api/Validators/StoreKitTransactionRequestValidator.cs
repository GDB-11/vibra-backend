using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Billing.Api.Validators;

internal sealed class StoreKitTransactionRequestValidator : IRequestValidator<StoreKitTransactionRequest>
{
    public IReadOnlyList<FieldError> Validate(StoreKitTransactionRequest request) =>
    [
        .. InputRules.StoreIdentifier(request.ProductId, "productId", InputRules.MaxProductIdLength),
        .. InputRules.StoreIdentifier(request.TransactionId, "transactionId", InputRules.MaxTransactionIdLength),
        .. InputRules.UtcDate(request.ExpiresDate, "expiresDate"),
    ];
}
