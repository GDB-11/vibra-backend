using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Vibra.Modules.Billing.Tests;

/// <summary>Los datos de derechos más lo necesario para vender: identificadores de la tienda.</summary>
internal static class StoreData
{
    public const string MonthlyPlan = "prueba.mensual";
    public const string AnnualPlan = "prueba.anual";
    public const string Album = "prueba.album";
    public const string Track = "prueba.pista";
    public const string OtherTrack = "prueba.otra";

    public const string Route = "/v1/storekit/transactions";

    public static async Task<EntitlementData> SeedAsync(BillingApi api)
    {
        var data = await EntitlementData.SeedAsync(api);

        await api.ExecuteAsync(
            """
            INSERT INTO billing."Plan" ("Interval", "PriceCents", "Currency", "StoreProductId")
            VALUES ('Annual', 7000, 'USD', @AnnualPlan);
            UPDATE catalog."Album" SET "StoreProductId" = @Album WHERE "AlbumCode" = @FirstAlbum;
            UPDATE catalog."Track" SET "StoreProductId" = @Track WHERE "TrackCode" = @FirstTrack;
            UPDATE catalog."Track" SET "StoreProductId" = @OtherTrack WHERE "TrackCode" = @OtherAlbumTrack;
            """,
            new
            {
                AnnualPlan,
                Album,
                Track,
                OtherTrack,
                EntitlementData.FirstAlbum,
                EntitlementData.FirstTrack,
                EntitlementData.OtherAlbumTrack,
            });

        return data;
    }

    public static Task<HttpResponseMessage> SendAsync(
        BillingApi api, string productId, string transactionId, DateTimeOffset? expiresDate = null, Guid? key = null) =>
        PostAsync(api.Client, new { productId, transactionId, expiresDate }, (key ?? Guid.NewGuid()).ToString());

    public static async Task<HttpResponseMessage> PostAsync(HttpClient client, object body, params string[] keys)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Route) { Content = JsonContent.Create(body) };

        foreach (var key in keys)
            request.Headers.Add("Idempotency-Key", key);

        return await client.SendAsync(request);
    }

    public static Task<long> PaymentsAsync(BillingApi api) =>
        api.ScalarAsync<long>("""SELECT count(*) FROM billing."Payment" """);

    public static Task<long> PurchasesAsync(BillingApi api) =>
        api.ScalarAsync<long>("""SELECT count(*) FROM billing."Purchase" """);

    public static Task<long> SubscriptionsAsync(BillingApi api) =>
        api.ScalarAsync<long>("""SELECT count(*) FROM billing."Subscription" """);

    public static async Task<JsonElement> OkAsync(Task<HttpResponseMessage> pending)
    {
        using var response = await pending;
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{response.StatusCode}: {body}");

        return JsonDocument.Parse(body).RootElement.Clone();
    }

    public static async Task<JsonElement> FailsAsync(
        Task<HttpResponseMessage> pending, HttpStatusCode status, string type)
    {
        using var response = await pending;

        return await Problem.AssertAsync(response, status, type);
    }
}
