namespace Vibra.Modules.Streaming.Tests;

/// <summary>Filas de Billing que dan o quitan derechos a las cuentas de la prueba.</summary>
internal static class BillingRights
{
    public static Task ClearAsync(this StreamingApi api) =>
        api.ExecuteAsync(
            """
            DELETE FROM billing."Subscription";
            DELETE FROM billing."Purchase";
            DELETE FROM billing."Payment";
            """);

    /// <summary>Suscripción cuyo periodo termina a <paramref name="endsIn"/> de la hora del reloj.</summary>
    public static Task SubscribeAsync(this StreamingApi api, TimeSpan endsIn)
    {
        var end = api.Clock.GetUtcNow() + endsIn;

        return api.ExecuteAsync(
            """
            INSERT INTO billing."Subscription"
                ("UserId", "PlanId", "Status", "CurrentPeriodStart", "CurrentPeriodEnd", "CancelAtPeriodEnd")
            SELECT u."UserId", p."PlanId", 'Active', @Start, @End, false
            FROM identity."User" u CROSS JOIN billing."Plan" p
            WHERE u."Email" = @Email
            """,
            new { api.Email, Start = end.AddDays(-30), End = end });
    }

    public static Task PurchaseTrackAsync(this StreamingApi api, Guid trackCode, string? email = null) =>
        api.PurchaseAsync("Track", trackCode, null, email ?? api.Email);

    public static Task PurchaseAlbumAsync(this StreamingApi api, Guid albumCode) =>
        api.PurchaseAsync("Album", null, albumCode, api.Email);

    /// <summary>Otra cuenta, para comprobar que sus compras no dan derechos a la de la sesión.</summary>
    public static async Task<string> AddOtherAccountAsync(this StreamingApi api)
    {
        var email = $"otra-{Guid.NewGuid():N}@example.com";
        await api.ExecuteAsync(
            """
            INSERT INTO identity."User"
                ("Email", "NormalizedEmail", "PasswordHash", "DisplayName", "SecurityStamp",
                 "ConcurrencyStamp", "AccessFailedCount")
            VALUES (@Email, upper(@Email), 'x', 'Otra', 'x', 'x', 0)
            """,
            new { Email = email });

        return email;
    }

    private static Task PurchaseAsync(
        this StreamingApi api, string itemType, Guid? trackCode, Guid? albumCode, string email) =>
        api.ExecuteAsync(
            """
            WITH payment AS (
                INSERT INTO billing."Payment"
                    ("UserId", "AmountCents", "Currency", "Status", "Kind", "IdempotencyKey")
                SELECT "UserId", 340, 'PEN', 'Succeeded', 'Purchase', @Key
                FROM identity."User" WHERE "Email" = @Email
                RETURNING "PaymentId", "UserId")
            INSERT INTO billing."Purchase"
                ("UserId", "ItemType", "TrackId", "AlbumId", "PriceCents", "Currency", "PaymentId", "PurchasedAt")
            SELECT "UserId", @ItemType,
                   (SELECT "TrackId" FROM catalog."Track" WHERE "TrackCode" = @TrackCode),
                   (SELECT "AlbumId" FROM catalog."Album" WHERE "AlbumCode" = @AlbumCode),
                   340, 'PEN', "PaymentId", @Now
            FROM payment
            """,
            new
            {
                Email = email,
                ItemType = itemType,
                TrackCode = trackCode,
                AlbumCode = albumCode,
                Key = Guid.NewGuid().ToString(),
                Now = api.Clock.GetUtcNow(),
            });
}
