using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Payments;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Domain;
using Vibra.Modules.Catalog.Application.Contracts;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Identity.Application.Services;
using Vibra.Shared.Domain;
using static Vibra.Modules.Billing.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Billing.Application.Services;

internal sealed class StoreKitService : IStoreKitService
{
    private const string ExpiresDateField = "expiresDate";

    // Un periodo anual con margen de sobra.
    private const int MaxYearsAhead = 2;

    private readonly IPaymentGateway _gateway;
    private readonly ITransactionRepository _transactions;
    private readonly IPlanRepository _plans;
    private readonly ICatalogProductLookup _products;
    private readonly IUserLookup _users;
    private readonly IEntitlementService _entitlements;
    private readonly TimeProvider _time;

    public StoreKitService(
        IPaymentGateway gateway,
        ITransactionRepository transactions,
        IPlanRepository plans,
        ICatalogProductLookup products,
        IUserLookup users,
        IEntitlementService entitlements,
        TimeProvider time)
    {
        _gateway = gateway;
        _transactions = transactions;
        _plans = plans;
        _products = products;
        _users = users;
        _entitlements = entitlements;
        _time = time;
    }

    public Task<Result<EntitlementsResponse, BillingModuleError>> RegisterAsync(
        Guid userCode, Guid idempotencyKey, StoreKitTransactionRequest request, CancellationToken cancellationToken) =>
        _gateway.VerifyAsync(request, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(verified => _users.FindUserIdAsync(userCode, cancellationToken)
                .MapErrorAsync(ToModuleError)
                .BindAsync(userId => FindProductAsync(verified.ProductId, cancellationToken)
                    .BindAsync(product => StoreAsync(userId, idempotencyKey, verified, product, cancellationToken))))
            .BindAsync(_ => _entitlements.GetAsync(userCode, cancellationToken));

    // Los planes tienen prioridad; el resto de los productos son del catálogo.
    private Task<Result<Product, BillingModuleError>> FindProductAsync(
        string storeProductId, CancellationToken cancellationToken) =>
        _plans.ListAsync(cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(plans => plans.FirstOrDefault(plan => plan.StoreProductId == storeProductId) is { } plan
                ? Task.FromResult(Result<Product, BillingModuleError>.Success(new Product.Subscription(plan)))
                : FindCatalogProductAsync(storeProductId, cancellationToken));

    private Task<Result<Product, BillingModuleError>> FindCatalogProductAsync(
        string storeProductId, CancellationToken cancellationToken) =>
        _products.FindByStoreProductIdAsync(storeProductId, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .EnsureNotNullAsync((BillingModuleError)new BillingModuleError.ProductNotFound())
            .MapAsync(item => (Product)new Product.Item(item));

    private Task<Result<Unit, BillingModuleError>> StoreAsync(
        long userId,
        Guid idempotencyKey,
        StoreKitTransactionRequest request,
        Product product,
        CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();

        StoreTransaction Transaction(int amountCents, string currency) =>
            new(userId, idempotencyKey, request.TransactionId, amountCents, currency, now);

        return product switch
        {
            Product.Subscription(var plan) => CheckPeriodEnd(request.ExpiresDate, now)
                .AsTask()
                .BindAsync(expiresAt => _transactions
                    .RegisterSubscriptionAsync(
                        Transaction(plan.PriceCents, plan.Currency), plan.PlanCode, expiresAt, cancellationToken)
                    .MapErrorAsync(ToModuleError)),
            Product.Item(var item) when request.ExpiresDate is null => _transactions
                .RegisterPurchaseAsync(
                    Transaction(item.PriceCents, item.Currency), item.Type, item.ItemId, cancellationToken)
                .MapErrorAsync(ToModuleError),
            Product.Item => Task.FromResult(Result<Unit, BillingModuleError>.Failure(
                Invalid("Una compra no tiene fecha de caducidad."))),
        };
    }

    // Una fecha pasada se admite: StoreKit también entrega renovaciones que ya terminaron.
    private static Result<DateTimeOffset, BillingModuleError> CheckPeriodEnd(
        DateTimeOffset? expiresDate, DateTimeOffset now)
    {
        if (expiresDate is not { } expiresAt)
            return Invalid("La fecha de caducidad es obligatoria en una suscripción.");

        if (expiresAt > now.AddYears(MaxYearsAhead))
            return Invalid("La fecha de caducidad está demasiado lejos.");

        // PostgreSQL guarda microsegundos: sin recortar, repetir la solicitud parecería un periodo posterior.
        return expiresAt.AddTicks(-(expiresAt.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    private static BillingModuleError Invalid(string message) =>
        new BillingModuleError.Validation([new FieldError(ExpiresDateField, message)]);

    private closed record Product
    {
        public sealed record Subscription(Plan Plan) : Product;

        public sealed record Item(CatalogProduct Value) : Product;
    }
}
