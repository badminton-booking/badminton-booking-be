using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.tests.integration.api;

public class OwnerDocumentValidationApiTests(OwnerDocumentApiFactory factory) : IClassFixture<OwnerDocumentApiFactory>
{
    private const string Front = "IDENTITY_FRONT";
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF];

    private async Task<(HttpClient Client, Guid Id)> CustomerAsync()
    {
        const string password = "Password-123456";
        var user = await factory.AddUserAsync($"{Guid.NewGuid():N}@example.com", password, UserStatus.Verified);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { user.Email, password });
        login.EnsureSuccessStatusCode();
        return (client, user.Id);
    }

    private static byte[] Image(int size, byte[] header)
    {
        var bytes = new byte[size];
        header.CopyTo(bytes, 0);
        return bytes;
    }

    private static async Task<Guid?> UploadAsync(HttpClient client, byte[]? bytes, string? type = Front,
        string name = "cccd.jpg", string mime = "image/jpeg", string? error = null)
    {
        using var form = new MultipartFormDataContent();
        if (type is not null) form.Add(new StringContent(type), "type");
        if (bytes is not null)
        {
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new(mime);
            form.Add(file, "image", name);
        }

        using var response = await client.PostAsync("/api/v1/owner-requests/documents", form);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        if (error is null)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var property = Assert.Single(body.EnumerateObject());
            Assert.Equal("documentId", property.Name);
            var id = property.Value.GetGuid();
            Assert.NotEqual(Guid.Empty, id);
            return id;
        }

        if (error == "Identity.DocumentUploadTooMany")
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(error, body.GetProperty("code").GetString());
        }
        else
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Equal("Validation.Failed", body.GetProperty("code").GetString());
            Assert.Equal(error, body.GetProperty("errors")[0].GetProperty("code").GetString());
        }
        return null;
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T11")]
    public async Task Three_supported_images_return_distinct_document_ids_only()
    {
        var (client, _) = await CustomerAsync();
        using var session = client;
        var png = Convert.FromHexString("89504E470D0A1A0A");
        var webp = Convert.FromHexString("524946460400000057454250");
        var front = await UploadAsync(client, Image(2_000_000, Jpg));
        var back = await UploadAsync(client, Image(2_000_000, png), "IDENTITY_BACK", "back.png", "image/png");
        var license = await UploadAsync(client, Image(2_000_000, webp), "BUSINESS_LICENSE", "license.webp", "image/webp");
        Assert.Distinct(new[] { front, back, license });
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T14")]
    public async Task Missing_or_unknown_type_is_rejected()
    {
        var (client, _) = await CustomerAsync();
        using var session = client;
        await UploadAsync(client, Jpg, null, error: "Identity.DocumentTypeRequired");
        await UploadAsync(client, Jpg, "bằng lái xe", error: "Identity.DocumentTypeRequired");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T15")]
    public async Task Unsupported_files_are_rejected_even_with_jpeg_metadata()
    {
        var (client, id) = await CustomerAsync();
        using var session = client;
        const string invalid = "Identity.DocumentImageInvalid";
        await UploadAsync(client, Convert.FromHexString("000000186674797068656963"), name: "cccd.heic", mime: "image/heic", error: invalid);
        await UploadAsync(client, "%PDF-1.7"u8.ToArray(), name: "cccd.pdf", mime: "application/pdf", error: invalid);
        await UploadAsync(client, [0x4D, 0x5A], error: invalid);
        Assert.False(await factory.QueryAsync(db => db.OwnerRequestDocuments.AnyAsync(x => x.UserId == id)));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T16")]
    public async Task Exact_limit_is_allowed_but_oversized_empty_and_missing_files_fail()
    {
        var (client, _) = await CustomerAsync();
        using var session = client;
        await UploadAsync(client, Image(5_000_000, Jpg));
        await UploadAsync(client, Image(5_000_001, Jpg), error: "Identity.DocumentImageTooLarge");
        await UploadAsync(client, [], error: "Identity.DocumentImageRequired");
        await UploadAsync(client, null, error: "Identity.DocumentImageRequired");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T21")]
    public async Task Size_validation_precedes_quota_check()
    {
        var (client, id) = await CustomerAsync();
        using var session = client;
        await factory.QueryAsync(db =>
        {
            var start = DateTimeOffset.UtcNow.AddHours(-1);
            db.AddRange(Enumerable.Range(0, 20).Select(i => new OwnerRequestDocument
            {
                UserId = id,
                StorageKey = $"seed/{id}/{i}",
                QuotaStartedAt = start
            }));
            return db.SaveChangesAsync();
        });
        await UploadAsync(client, Image(6_000_000, Jpg), error: "Identity.DocumentImageTooLarge");
        await UploadAsync(client, Image(2_000_000, Jpg), error: "Identity.DocumentUploadTooMany");
    }
}
