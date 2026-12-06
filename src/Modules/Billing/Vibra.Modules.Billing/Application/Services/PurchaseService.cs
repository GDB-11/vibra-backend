using BindSharp;
using Vibra.Modules.Billing.Application.Contracts;
using Vibra.Modules.Billing.Application.Errors;
using Vibra.Modules.Billing.Application.Repositories;
using Vibra.Modules.Billing.Domain;
using Vibra.Modules.Catalog.Application.Services;
using Vibra.Modules.Identity.Application.Services;
using Vibra.Shared.Domain;
using static Vibra.Modules.Billing.Application.Errors.ErrorTranslation;

namespace Vibra.Modules.Billing.Application.Services;

internal sealed class PurchaseService : IPurchaseService
{
    private readonly IPurchaseRepository _purchases;
    private readonly IUserLookup _users;
    private readonly ICatalogCodeLookup _catalogCodes;

    public PurchaseService(IPurchaseRepository purchases, IUserLookup users, ICatalogCodeLookup catalogCodes)
    {
        _purchases = purchases;
        _users = users;
        _catalogCodes = catalogCodes;
    }

    public Task<Result<Page<PurchaseResponse>, BillingModuleError>> ListAsync(
        Guid userCode, PageRequest page, CancellationToken cancellationToken) =>
        _users.FindUserIdAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .BindAsync(userId => _purchases.ListAsync(userId, page, cancellationToken)
                .MapErrorAsync(ToModuleError))
            .BindAsync(purchases => ToPageAsync(purchases, page, cancellationToken));

    private Task<Result<Page<PurchaseResponse>, BillingModuleError>> ToPageAsync(
        IReadOnlyList<Purchase> purchases, PageRequest page, CancellationToken cancellationToken) =>
        _catalogCodes.MapTrackCodesAsync([.. purchases.Select(purchase => purchase.TrackId).OfType<long>()], cancellationToken)
            .BindAsync(trackCodes => _catalogCodes
                .MapAlbumCodesAsync([.. purchases.Select(purchase => purchase.AlbumId).OfType<long>()], cancellationToken)
                .MapAsync(albumCodes => Page.From(
                    [.. purchases.Select(purchase => ToResponse(purchase, trackCodes, albumCodes))],
                    page.Limit,
                    CursorKind.Purchase,
                    response => response.PurchaseId)))
            .MapErrorAsync(ToModuleError);

    // Las claves foráneas impiden que falte la pista o el álbum de una compra.
    private static PurchaseResponse ToResponse(
        Purchase purchase,
        IReadOnlyDictionary<long, Guid> trackCodes,
        IReadOnlyDictionary<long, Guid> albumCodes) =>
        new(
            purchase.PurchaseCode,
            purchase.ItemType,
            purchase.ItemType == PurchaseItemType.Track
                ? trackCodes[purchase.TrackId!.Value]
                : albumCodes[purchase.AlbumId!.Value],
            purchase.PriceCents,
            purchase.Currency,
            purchase.PurchasedAt);
}
