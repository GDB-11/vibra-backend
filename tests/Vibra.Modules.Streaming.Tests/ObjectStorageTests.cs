using System.Web;
using Microsoft.Extensions.Options;
using Vibra.Modules.Streaming.Infrastructure.Storage;

namespace Vibra.Modules.Streaming.Tests;

public sealed class ObjectStorageTests
{
    // Firmar no usa la red. El SDK calcula la vigencia con el reloj real.
    [Fact]
    public async Task Signs_a_short_lived_put_url_for_the_upload_key()
    {
        using var storage = new R2AudioObjectStorage(
            Options.Create(new ObjectStorageSettings
            {
                ServiceUrl = "https://cuenta.r2.example.test",
                AccessKeyId = "clave",
                SecretAccessKey = "secreto-solo-para-pruebas",
            }),
            TimeProvider.System);
        var key = Guid.NewGuid();

        var result = await storage.CreateUploadUrlAsync(key, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var url = result.Value.Url;
        var query = HttpUtility.ParseQueryString(url.Query);
        Assert.Equal("https", url.Scheme);
        Assert.Equal($"/vibra-music/uploads/{key}.flac", url.AbsolutePath);
        Assert.InRange(int.Parse(query["X-Amz-Expires"]!), 890, 900);
        Assert.Contains("content-type", query["X-Amz-SignedHeaders"]);
        Assert.Contains("/auto/s3/aws4_request", query["X-Amz-Credential"]);
        Assert.DoesNotContain("secreto", url.ToString());
    }

    [Theory]
    [InlineData("", "a", "b")]
    [InlineData("http://cuenta.r2.example.test", "a", "b")]
    [InlineData("https://cuenta.r2.example.test", "", "b")]
    [InlineData("https://cuenta.r2.example.test", "a", "")]
    public void Settings_need_an_https_endpoint_and_both_keys(string url, string key, string secret) =>
        Assert.False(new ObjectStorageSettings
        {
            ServiceUrl = url,
            AccessKeyId = key,
            SecretAccessKey = secret,
        }.IsComplete());
}
