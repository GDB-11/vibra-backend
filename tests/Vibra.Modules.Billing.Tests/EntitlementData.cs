namespace Vibra.Modules.Billing.Tests;

/// <summary>Dos álbumes, un plan y dos cuentas, y las filas que cada prueba añade.</summary>
internal sealed class EntitlementData
{
    public static readonly Guid PlanCode = new("11111111-1111-4111-8111-111111111111");
    public static readonly Guid FirstAlbum = new("b0000000-0000-4000-8000-000000000001");
    public static readonly Guid SecondAlbum = new("b0000000-0000-4000-8000-000000000002");
    public static readonly Guid FirstTrack = new("d0000000-0000-4000-8000-000000000001");
    public static readonly Guid SecondTrack = new("d0000000-0000-4000-8000-000000000002");
    public static readonly Guid OtherAlbumTrack = new("d0000000-0000-4000-8000-000000000003");

    private readonly BillingApi _api;

    private EntitlementData(BillingApi api)
    {
        _api = api;
    }

    /// <summary>Cuenta con la sesión iniciada.</summary>
    public long UserId { get; private set; }

    /// <summary>Otra cuenta, para comprobar que sus derechos no se comparten.</summary>
    public long OtherUserId { get; private set; }

    public static async Task<EntitlementData> SeedAsync(BillingApi api)
    {
        var data = new EntitlementData(api);

        await api.ExecuteAsync(
            """
            INSERT INTO billing."Plan" ("PlanCode", "Interval", "PriceCents", "Currency", "StoreProductId")
            VALUES (@PlanCode, 'Monthly', 700, 'USD', 'prueba.mensual');

            INSERT INTO catalog."Artist" ("ArtistCode", "Name") VALUES ('a0000000-0000-4000-8000-000000000001', 'Banda');

            INSERT INTO catalog."Album" ("AlbumCode", "ArtistId", "Title", "ReleaseDate", "PriceCents", "Currency")
            SELECT v.code, ar."ArtistId", v.title, '2022-03-01', 2490, 'PEN'
            FROM (VALUES (@FirstAlbum, 'Primero'), (@SecondAlbum, 'Segundo')) AS v(code, title)
            CROSS JOIN catalog."Artist" ar;
            """,
            new { PlanCode, FirstAlbum, SecondAlbum });

        await data.AddTrackAsync(FirstTrack, FirstAlbum, 1);
        await data.AddTrackAsync(SecondTrack, FirstAlbum, 2);
        await data.AddTrackAsync(OtherAlbumTrack, SecondAlbum, 1);

        data.UserId = await api.ScalarAsync<long>(
            """SELECT "UserId" FROM identity."User" WHERE "Email" = @Email""", new { api.Email });
        data.OtherUserId = await api.ScalarAsync<long>(
            """
            INSERT INTO identity."User"
                ("Email", "NormalizedEmail", "PasswordHash", "DisplayName", "SecurityStamp",
                 "ConcurrencyStamp", "AccessFailedCount")
            VALUES ('otra@example.com', 'OTRA@EXAMPLE.COM', 'x', 'Otra', 'x', 'x', 0)
            RETURNING "UserId"
            """);

        return data;
    }

    public Task AddTrackAsync(Guid trackCode, Guid albumCode, int number) =>
        _api.ExecuteAsync(
            """
            INSERT INTO catalog."Track"
                ("TrackCode", "AlbumId", "Title", "DiscNumber", "TrackNumber", "DurationMs", "Status", "PriceCents", "Currency")
            SELECT @TrackCode, "AlbumId", 'Pista', 1, @Number, 200000, 'Ready', 340, 'PEN'
            FROM catalog."Album" WHERE "AlbumCode" = @AlbumCode
            """,
            new { TrackCode = trackCode, AlbumCode = albumCode, Number = number });

    public Task<long> TrackIdAsync(Guid trackCode) =>
        _api.ScalarAsync<long>(
            """SELECT "TrackId" FROM catalog."Track" WHERE "TrackCode" = @TrackCode""", new { TrackCode = trackCode });

    /// <summary>Suscripción cuyo periodo termina a <paramref name="endsIn"/> de la hora del reloj.</summary>
    public Task AddSubscriptionAsync(
        TimeSpan endsIn, string status = "Active", bool cancelAtPeriodEnd = false, long? userId = null)
    {
        var end = _api.Clock.GetUtcNow() + endsIn;

        return _api.ExecuteAsync(
            """
            INSERT INTO billing."Subscription"
                ("UserId", "PlanId", "Status", "CurrentPeriodStart", "CurrentPeriodEnd", "CancelAtPeriodEnd")
            SELECT @UserId, "PlanId", @Status, @Start, @End, @CancelAtPeriodEnd FROM billing."Plan"
            """,
            new
            {
                UserId = userId ?? UserId,
                Status = status,
                Start = end.AddDays(-30),
                End = end,
                CancelAtPeriodEnd = cancelAtPeriodEnd,
            });
    }

    public Task PurchaseTrackAsync(Guid trackCode, long? userId = null) =>
        PurchaseAsync("Track", trackCode, null, userId ?? UserId);

    public Task PurchaseAlbumAsync(Guid albumCode, long? userId = null) =>
        PurchaseAsync("Album", null, albumCode, userId ?? UserId);

    /// <summary>Reembolso simulado: el pago queda reembolsado y la compra se borra (decisión 009).</summary>
    public Task RefundAllAsync() =>
        _api.ExecuteAsync(
            """
            UPDATE billing."Payment" SET "Status" = 'Refunded' WHERE "UserId" = @UserId;
            DELETE FROM billing."Purchase" WHERE "UserId" = @UserId;
            """,
            new { UserId });

    private Task PurchaseAsync(string itemType, Guid? trackCode, Guid? albumCode, long userId) =>
        _api.ExecuteAsync(
            """
            WITH payment AS (
                INSERT INTO billing."Payment"
                    ("UserId", "AmountCents", "Currency", "Status", "Kind", "IdempotencyKey")
                VALUES (@UserId, 340, 'PEN', 'Succeeded', 'Purchase', @Key)
                RETURNING "PaymentId")
            INSERT INTO billing."Purchase"
                ("UserId", "ItemType", "TrackId", "AlbumId", "PriceCents", "Currency", "PaymentId", "PurchasedAt")
            SELECT @UserId, @ItemType,
                   (SELECT "TrackId" FROM catalog."Track" WHERE "TrackCode" = @TrackCode),
                   (SELECT "AlbumId" FROM catalog."Album" WHERE "AlbumCode" = @AlbumCode),
                   340, 'PEN', "PaymentId", @Now
            FROM payment
            """,
            new
            {
                UserId = userId,
                ItemType = itemType,
                TrackCode = trackCode,
                AlbumCode = albumCode,
                Key = Guid.NewGuid().ToString(),
                Now = _api.Clock.GetUtcNow(),
            });
}
