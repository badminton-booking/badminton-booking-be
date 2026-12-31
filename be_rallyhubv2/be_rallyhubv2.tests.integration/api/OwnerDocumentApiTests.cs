using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

// Lượt, khóa, quyền. Các ca sai định dạng, dung lượng, loại giấy tờ nằm ở file test của validator
public class OwnerDocumentApiTests(OwnerDocumentApiFactory factory) : IClassFixture<OwnerDocumentApiFactory>
{
    private const string Url = "/api/v1/owner-requests/documents";
    private const string Password = "Password-123456";
    private const string TooMany = "Identity.DocumentUploadTooMany";
    private static readonly string[] Types = ["IDENTITY_FRONT", "IDENTITY_BACK", "BUSINESS_LICENSE"];
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

    //---------- Hàm hỗ trợ ----------

    private async Task<HttpClient> SignInAsync(string email, string password)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        (await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password })).EnsureSuccessStatusCode();
        return client;
    }

    private async Task<(HttpClient Client, Guid UserId)> CustomerAsync()
    {
        var user = await factory.AddUserAsync($"{Guid.NewGuid():N}@example.com", Password, UserStatus.Verified);
        return (await SignInAsync(user.Email, Password), user.Id);
    }

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, string type = "IDENTITY_FRONT", byte[]? image = null)
        => client.PostAsync(Url, new MultipartFormDataContent
        {
            { new StringContent(type), "type" },
            { new ByteArrayContent(image ?? Jpg), "image", "cccd.jpg" }
        });

    private static async Task<Guid> IdOfAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("documentId").GetGuid();
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private Task<List<OwnerRequestDocument>> DocumentsOfAsync(Guid userId)
        => factory.QueryAsync(db => db.OwnerRequestDocuments.AsNoTracking().Where(x => x.UserId == userId).ToListAsync());

    // Chèn sẵn ảnh cho nhanh, đợt bắt đầu 1 giờ trước
    private Task SeedAsync(Guid userId, int count)
        => factory.QueryAsync(db =>
        {
            var startedAt = DateTimeOffset.UtcNow.AddHours(-1);
            db.AddRange(Enumerable.Range(0, count).Select(i => new OwnerRequestDocument
            {
                UserId = userId,
                StorageKey = $"seed/{i}",
                QuotaStartedAt = startedAt
            }));
            return db.SaveChangesAsync();
        });

    //---------- Quyền ----------

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T12")]
    public async Task Anonymous_and_admin_cannot_upload()
    {
        var uploads = factory.Storage.Uploaded.Count;

        await AssertErrorAsync(await UploadAsync(factory.CreateClient()), HttpStatusCode.Unauthorized, "Auth.Unauthorized");
        var admin = await SignInAsync(AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        await AssertErrorAsync(await UploadAsync(admin), HttpStatusCode.Forbidden, "Auth.Forbidden");

        Assert.Equal(uploads, factory.Storage.Uploaded.Count);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T13")]
    public async Task Pending_applicant_and_owner_can_still_upload()
    {
        var (applicant, applicantId) = await CustomerAsync();
        var (owner, ownerId) = await CustomerAsync();
        await factory.QueryAsync(async db =>
        {
            db.Add(new OwnerRequest
            {
                UserId = applicantId,
                BusinessName = "An Phú",
                LegalRepresentativeName = "Nguyễn Văn An",
                IdentityFrontImageUrl = "front",
                IdentityBackImageUrl = "back"
            });
            var roleId = await db.Roles.Where(x => x.RoleKey == RoleKey.Owner).Select(x => x.Id).SingleAsync();
            db.Add(new UserRole { UserId = ownerId, RoleId = roleId });
            return await db.SaveChangesAsync();
        });

        await IdOfAsync(await UploadAsync(applicant));
        await IdOfAsync(await UploadAsync(owner));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T25")]
    public async Task Banned_user_is_rejected_and_old_images_remain()
    {
        var (client, userId) = await CustomerAsync();
        await IdOfAsync(await UploadAsync(client));
        await factory.QueryAsync(db => db.Users.Where(x => x.Id == userId)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.Status, UserStatus.Banned)));
        await factory.Services.GetRequiredService<ICacheService>().RemoveAsync($"permissions:{userId}", default);

        await AssertErrorAsync(await UploadAsync(client), HttpStatusCode.Forbidden, "Auth.Forbidden");

        Assert.Single(await DocumentsOfAsync(userId));
    }

    //---------- Lưu ảnh ----------

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T17")]
    public async Task Each_image_keeps_its_uploader_and_type()
    {
        var (an, anId) = await CustomerAsync();
        var (binh, binhId) = await CustomerAsync();

        var front = await IdOfAsync(await UploadAsync(an, "IDENTITY_FRONT"));
        var back = await IdOfAsync(await UploadAsync(an, "IDENTITY_BACK"));
        var license = await IdOfAsync(await UploadAsync(binh, "BUSINESS_LICENSE"));

        var ofAn = await DocumentsOfAsync(anId);
        var ofBinh = Assert.Single(await DocumentsOfAsync(binhId));
        Assert.Equal(2, ofAn.Count);
        Assert.Equal(OwnerDocumentType.IdentityFront, ofAn.Single(x => x.Id == front).Type);
        Assert.Equal(OwnerDocumentType.IdentityBack, ofAn.Single(x => x.Id == back).Type);
        Assert.Equal((license, OwnerDocumentType.BusinessLicense), (ofBinh.Id, ofBinh.Type));
        Assert.All(ofAn.Append(ofBinh), x => Assert.Null(x.OwnerRequestId));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T18")]
    public async Task Uploading_the_same_image_again_keeps_the_old_one()
    {
        var (client, userId) = await CustomerAsync();

        var first = await IdOfAsync(await UploadAsync(client));
        var second = await IdOfAsync(await UploadAsync(client));

        var keys = (await DocumentsOfAsync(userId)).Select(x => x.StorageKey).ToList();
        Assert.NotEqual(first, second);
        Assert.Equal(2, keys.Distinct().Count());
        Assert.Empty(keys.Intersect(factory.Storage.Deleted));
    }

    //---------- Lượt ----------

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T19")]
    public async Task Twenty_images_per_24_hours_for_each_user()
    {
        var (an, anId) = await CustomerAsync();
        var (binh, _) = await CustomerAsync();
        for (var i = 0; i < 20; i++)
            await IdOfAsync(await UploadAsync(an, Types[i % 3]));

        await AssertErrorAsync(await UploadAsync(an), HttpStatusCode.BadRequest, TooMany);
        await IdOfAsync(await UploadAsync(binh));

        // Giả như đợt này bắt đầu từ 24 giờ trước
        await factory.QueryAsync(db => db.OwnerRequestDocuments.Where(x => x.UserId == anId)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.QuotaStartedAt, x => x.QuotaStartedAt.AddHours(-24))));
        await IdOfAsync(await UploadAsync(an));

        var batches = (await DocumentsOfAsync(anId)).GroupBy(x => x.QuotaStartedAt).OrderBy(x => x.Key).Select(x => x.Count());
        Assert.Equal([20, 1], batches);
    }

    [Fact(Skip = "Chờ validator của Huy, ghép xong thì bỏ Skip"), Trait("Spec", "TDD-IDENTITY-003/T20")]
    public async Task Rejected_files_do_not_use_the_quota()
    {
        var (client, _) = await CustomerAsync();
        for (var i = 0; i < 5; i++)
            await AssertErrorAsync(await UploadAsync(client, image: "%PDF-1.7 not an image"u8.ToArray()),
                HttpStatusCode.UnprocessableEntity, "Validation.Failed");

        for (var i = 0; i < 20; i++)
            await IdOfAsync(await UploadAsync(client));

        await AssertErrorAsync(await UploadAsync(client), HttpStatusCode.BadRequest, TooMany);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T22")]
    public async Task Storage_failure_does_not_use_the_quota()
    {
        var (client, userId) = await CustomerAsync();
        await SeedAsync(userId, 19);

        factory.Storage.Fail = true;
        try
        {
            await AssertErrorAsync(await UploadAsync(client), HttpStatusCode.InternalServerError, "Common.Unexpected");
        }
        finally
        {
            factory.Storage.Fail = false;
        }

        Assert.Equal(19, (await DocumentsOfAsync(userId)).Count);
        await IdOfAsync(await UploadAsync(client));
        Assert.Equal(20, (await DocumentsOfAsync(userId)).Count);
    }

    //---------- Đồng thời ----------

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T23")]
    public async Task Two_devices_cannot_both_take_the_last_slot()
    {
        var (client, userId) = await CustomerAsync();
        await SeedAsync(userId, 19);
        var deleted = factory.Storage.Deleted.Count;

        // Giữ cả 2 request tới khi cả hai đã tải lên xong, nên cả hai đều đã qua lần kiểm lượt đầu
        var bothUploaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var arrived = 0;
        factory.Storage.OnUploaded = () =>
        {
            if (Interlocked.Increment(ref arrived) == 2) bothUploaded.SetResult();
            return bothUploaded.Task.WaitAsync(TimeSpan.FromSeconds(15));
        };

        HttpResponseMessage[] responses;
        try
        {
            responses = await Task.WhenAll(UploadAsync(client), UploadAsync(client));
        }
        finally
        {
            factory.Storage.OnUploaded = null;
        }

        await IdOfAsync(Assert.Single(responses, x => x.IsSuccessStatusCode));
        await AssertErrorAsync(Assert.Single(responses, x => !x.IsSuccessStatusCode), HttpStatusCode.BadRequest, TooMany);
        Assert.Equal(20, (await DocumentsOfAsync(userId)).Count);
        Assert.Equal(deleted + 1, factory.Storage.Deleted.Count);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T24")]
    public async Task Waiting_for_storage_holds_no_lock()
    {
        var (an, anId) = await CustomerAsync();
        var (binh, _) = await CustomerAsync();
        var anUploaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        factory.Storage.OnUploaded = () =>
        {
            factory.Storage.OnUploaded = null; //chỉ giữ request của An
            anUploaded.SetResult();
            return release.Task;
        };

        var anRequest = UploadAsync(an);
        try
        {
            await anUploaded.Task.WaitAsync(TimeSpan.FromSeconds(15));

            // NOWAIT: dòng đang bị khóa thì câu này báo lỗi ngay
            await factory.QueryAsync(async db =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync();
                return await db.Database.ExecuteSqlAsync($"SELECT 1 FROM users WHERE id = {anId} FOR NO KEY UPDATE NOWAIT");
            });
            await IdOfAsync(await UploadAsync(binh));
            Assert.False(anRequest.IsCompleted);
        }
        finally
        {
            release.TrySetResult();
        }

        await IdOfAsync(await anRequest);
    }
}
