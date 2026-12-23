using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

//IClassFixture: dựng 1 API thật + PostgreSQL thật cho cả class, các test dùng chung
public class FavoriteApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private const string Url = "/api/v1/favorites";

    //---------- hàm hỗ trợ ----------

    private async Task<HttpClient> SignedInAsync(string email, string password)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");   //request ghi cần Origin hợp lệ
        (await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password })).EnsureSuccessStatusCode();
        return client;
    }

    //Customer mới (email ngẫu nhiên để các test không đụng nhau)
    private async Task<(HttpClient Client, Guid UserId)> CustomerAsync()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        var user = await factory.AddUserAsync(email, "Password-123456", UserStatus.Verified);
        return (await SignedInAsync(email, "Password-123456"), user.Id);
    }

    //Facility cần OwnerProfile, OwnerProfile cần User + OwnerRequest nên phải dựng đủ chuỗi
    private async Task<Facility> AddFacilityAsync(string name = "Sân", FacilityStatus status = FacilityStatus.Active,
        string? coverUrl = null, bool deleted = false)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var owner = new User { Email = $"{Guid.NewGuid():N}@owner.test", Status = UserStatus.Verified, Profile = new UserProfile { FullName = "Owner" } };
        var request = new OwnerRequest { User = owner, Status = OwnerRequestStatus.Approved, BusinessName = "T", LegalRepresentativeName = "T", IdentityFrontImageUrl = "f", IdentityBackImageUrl = "b" };
        var facility = new Facility
        {
            OwnerProfile = new OwnerProfile { User = owner, ApprovedOwnerRequest = request, BusinessName = "T" },
            Name = name, AddressLine = "12 Nguyễn Văn Linh", District = "Quận 7", Province = "TP.HCM",
            Status = status, IsDeleted = deleted,
        };
        if (coverUrl is not null)
            facility.Images.Add(new FacilityImage { ImageUrl = coverUrl, StorageKey = "k", IsCover = true });

        db.Add(facility);
        await db.SaveChangesAsync();
        return facility;
    }

    //chèn 1 lượt thích. Delay nhỏ để CreatedAt mỗi lượt khác nhau => thứ tự sắp xếp rõ ràng
    private async Task LikeAsync(Guid userId, Guid facilityId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(new FavoriteFacility { UserId = userId, FacilityId = facilityId });
        await db.SaveChangesAsync();
        await Task.Delay(20);
    }

    //đọc thẳng dòng yêu thích (bỏ qua global filter) để thấy cả dòng đã xóa mềm
    private Task<FavoriteFacility> RowAsync(Guid userId, Guid facilityId)
        => factory.QueryAsync(db => db.Set<FavoriteFacility>().IgnoreQueryFilters()
            .SingleAsync(x => x.UserId == userId && x.FacilityId == facilityId));

    private static async Task<string?> CodeAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private static async Task<JsonElement> GetPageAsync(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(Url + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string[] Names(JsonElement page)
        => page.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("name").GetString()!).ToArray();

    //---------- GET /favorites (List) ----------

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T02")]
    public async Task List_anonymous_gets_401()
    {
        var response = await factory.CreateClient().GetAsync(Url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Auth.Unauthorized", await CodeAsync(response));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T03")]
    public async Task List_admin_without_customer_role_gets_403()
    {
        var admin = await SignedInAsync(AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

        var response = await admin.GetAsync(Url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Auth.Forbidden", await CodeAsync(response));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T13")]
    public async Task List_with_no_favorites_is_an_empty_page()
    {
        var (client, _) = await CustomerAsync();

        var page = await GetPageAsync(client);

        Assert.Empty(page.GetProperty("items").EnumerateArray());
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, page.GetProperty("totalPages").GetInt32());
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T01")]
    public async Task List_returns_name_address_cover_and_active_flag()
    {
        var (client, userId) = await CustomerAsync();
        var facility = await AddFacilityAsync("Sân Quận 7", coverUrl: "https://img.test/cover.jpg");
        await LikeAsync(userId, facility.Id);

        var page = await GetPageAsync(client);

        var item = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(facility.Id, item.GetProperty("facilityId").GetGuid());
        Assert.Equal("12 Nguyễn Văn Linh, Quận 7, TP.HCM", item.GetProperty("address").GetString());
        Assert.Equal("https://img.test/cover.jpg", item.GetProperty("coverImageUrl").GetString());
        Assert.True(item.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T09")]
    public async Task List_keeps_a_suspended_facility_but_flags_it_inactive()
    {
        var (client, userId) = await CustomerAsync();
        var facility = await AddFacilityAsync(status: FacilityStatus.Inactive);
        await LikeAsync(userId, facility.Id);

        var page = await GetPageAsync(client);

        var item = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.False(item.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T10")]
    public async Task List_hides_a_deleted_facility_and_a_removed_favorite()
    {
        var (client, userId) = await CustomerAsync();
        var gone = await AddFacilityAsync("Đã xóa", deleted: true);
        var removed = await AddFacilityAsync("Đã bỏ thích");
        var kept = await AddFacilityAsync("Còn");
        foreach (var f in new[] { gone, removed, kept }) await LikeAsync(userId, f.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{removed.Id}")).StatusCode);

        var page = await GetPageAsync(client);

        Assert.Equal(["Còn"], Names(page));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T04")]
    public async Task List_shows_only_the_callers_own_favorites()
    {
        var (_, anId) = await CustomerAsync();
        var (binh, _) = await CustomerAsync();
        await LikeAsync(anId, (await AddFacilityAsync("Của An")).Id);

        var page = await GetPageAsync(binh);

        Assert.Empty(page.GetProperty("items").EnumerateArray());
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T12")]
    public async Task List_puts_newest_like_first_and_splits_pages()
    {
        var (client, userId) = await CustomerAsync();
        foreach (var name in new[] { "A", "B", "C" })
            await LikeAsync(userId, (await AddFacilityAsync(name)).Id);

        var first = await GetPageAsync(client, "?page=1&pageSize=2");
        var second = await GetPageAsync(client, "?page=2&pageSize=2");

        Assert.Equal(["C", "B"], Names(first));
        Assert.Equal(["A"], Names(second));
        Assert.Equal(3, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, first.GetProperty("totalPages").GetInt32());
    }

    //---------- DELETE /favorites/{facilityId} (Remove) ----------

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T02")]
    public async Task Remove_anonymous_gets_401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");

        var response = await client.DeleteAsync($"{Url}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T07")]
    public async Task Remove_soft_deletes_once_then_second_call_is_404()
    {
        var (client, userId) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await LikeAsync(userId, facility.Id);
        var before = await RowAsync(userId, facility.Id);

        var first = await client.DeleteAsync($"{Url}/{facility.Id}");
        var second = await client.DeleteAsync($"{Url}/{facility.Id}");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        var after = await RowAsync(userId, facility.Id);
        Assert.Equal(before.Id, after.Id);   //vẫn là chính dòng đó, chỉ đánh dấu xóa
        Assert.True(after.IsDeleted);
        Assert.NotNull(after.UpdatedAt);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Equal("Favorite.NotFound", await CodeAsync(second));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T04")]
    public async Task Remove_cannot_touch_someone_elses_favorite()
    {
        var (_, anId) = await CustomerAsync();
        var (binh, _) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await LikeAsync(anId, facility.Id);

        var response = await binh.DeleteAsync($"{Url}/{facility.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False((await RowAsync(anId, facility.Id)).IsDeleted);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T10")]
    public async Task Remove_of_a_deleted_facility_is_404()
    {
        var (client, userId) = await CustomerAsync();
        var facility = await AddFacilityAsync(deleted: true);
        await LikeAsync(userId, facility.Id);

        var response = await client.DeleteAsync($"{Url}/{facility.Id}");

        Assert.Equal("Favorite.NotFound", await CodeAsync(response));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T14")]
    public async Task Remove_empty_guid_is_422_and_malformed_guid_is_400()
    {
        var (client, _) = await CustomerAsync();

        var empty = await client.DeleteAsync($"{Url}/{Guid.Empty}");
        var bad = await client.DeleteAsync($"{Url}/abc");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
        Assert.Equal("Favorite.FacilityIdRequired",
            (await empty.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors")[0].GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal("Common.BadRequest", await CodeAsync(bad));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T17")]
    public async Task Remove_with_foreign_origin_is_rejected_and_favorite_is_kept()
    {
        var (client, userId) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await LikeAsync(userId, facility.Id);
        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", "http://evil.example");

        var response = await client.DeleteAsync($"{Url}/{facility.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Common.OriginNotAllowed", await CodeAsync(response));
        Assert.False((await RowAsync(userId, facility.Id)).IsDeleted);
    }
}
