using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.infrastructure.persistence;
using be_rallyhubv2.infrastructure.persistence.repositories;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

//Gọi HTTP thật xuống PostgreSQL và Redis thật (trong Docker), cả class dùng chung 1 API
//Mỗi test tự tạo khách và cơ sở riêng nên k đụng dữ liệu của nhau
//Test nào cần tự chọn giờ thích hoặc cần nhiều dòng thì chèn thẳng vào database bằng LikeAsync, còn lại đi qua POST thật
public class FavoriteApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private const string Url = "/api/v1/favorites";
    private const string Password = "Password-123456";
    private static readonly DateTimeOffset EightAm = new(2026, 12, 21, 1, 0, 0, TimeSpan.Zero); //8h sáng giờ Việt Nam

    //---------- Hàm hỗ trợ ----------

    private static async Task<HttpClient> SignedInAsync(WebApplicationFactory<Program> api, string email, string password)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost"); //request ghi bắt buộc có Origin hợp lệ
        (await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password })).EnsureSuccessStatusCode();
        return client;
    }

    //extraRole: chủ sân, staff vẫn giữ role Customer (ADR-009)
    private async Task<(HttpClient Client, User User)> CustomerAsync(RoleKey? extraRole = null)
    {
        var user = await factory.AddUserAsync($"{Guid.NewGuid():N}@example.com", Password, UserStatus.Verified);

        if (extraRole is { } role)
            await factory.QueryAsync(async db =>
            {
                var roleId = await db.Set<Role>().Where(x => x.RoleKey == role).Select(x => x.Id).SingleAsync();
                db.Add(new UserRole { UserId = user.Id, RoleId = roleId });
                return await db.SaveChangesAsync();
            });

        return (await SignedInAsync(factory, user.Email, Password), user);
    }

    //Cơ sở phải có OwnerProfile, OwnerProfile lại phải có User và OwnerRequest nên cần dựng đủ chuỗi
    private Task<Guid[]> AddFacilitiesAsync(int count, Action<Facility>? customize = null)
        => factory.QueryAsync(async db =>
        {
            var user = new User { Email = $"{Guid.NewGuid():N}@owner.test", Status = UserStatus.Verified, Profile = new UserProfile { FullName = "Owner" } };
            var request = new OwnerRequest
            {
                User = user,
                Status = OwnerRequestStatus.Approved,
                BusinessName = "T",
                LegalRepresentativeName = "T",
                IdentityFrontImageUrl = "f",
                IdentityBackImageUrl = "b"
            };
            var owner = new OwnerProfile { User = user, ApprovedOwnerRequest = request, BusinessName = "T" };

            var facilities = Enumerable.Range(1, count).Select(number => new Facility
            {
                OwnerProfile = owner,
                Name = $"Sân {number}",
                AddressLine = "12 Nguyễn Văn Linh",
                District = "Quận 7",
                Province = "TP.HCM",
                Status = FacilityStatus.Active
            }).ToArray();

            foreach (var facility in facilities) customize?.Invoke(facility);

            db.AddRange(facilities);
            await db.SaveChangesAsync();
            return facilities.Select(x => x.Id).ToArray();
        });

    private async Task<Guid> AddFacilityAsync(Action<Facility>? customize = null)
        => (await AddFacilitiesAsync(1, customize))[0];

    //Interceptor luôn ghi đè CreatedAt lúc INSERT nên phải UPDATE lại sau để tự chọn được giờ thích
    private Task LikeAsync(Guid userId, DateTimeOffset at, params Guid[] facilityIds)
        => factory.QueryAsync(async db =>
        {
            db.AddRange(facilityIds.Select(id => new FavoriteFacility { UserId = userId, FacilityId = id }));
            await db.SaveChangesAsync();
            return await db.Set<FavoriteFacility>()
                .Where(x => x.UserId == userId && facilityIds.Contains(x.FacilityId))
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.CreatedAt, at));
        });

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, Guid facilityId)
        => client.PostAsync($"{Url}/{facilityId}", null);

    private static async Task AddAsync(HttpClient client, Guid facilityId)
        => Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(client, facilityId)).StatusCode);

    private Task SetStatusAsync(Guid facilityId, FacilityStatus status)
        => factory.QueryAsync(db => db.Set<Facility>().Where(x => x.Id == facilityId)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.Status, status)));

    //Bỏ qua bộ lọc IsDeleted để thấy cả dòng đã xóa mềm. Single => cũng kiểm luôn chỉ có đúng 1 dòng vật lý
    private Task<FavoriteFacility> RowAsync(Guid userId, Guid facilityId)
        => factory.QueryAsync(db => db.Set<FavoriteFacility>().IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(x => x.UserId == userId && x.FacilityId == facilityId));

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> ListAsync(HttpClient client, string query = "")
        => await JsonAsync(await client.GetAsync(Url + query), HttpStatusCode.OK);

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
        => Assert.Equal(code, (await JsonAsync(response, status)).GetProperty("code").GetString());

    private static JsonElement[] Items(JsonElement page) => page.GetProperty("items").EnumerateArray().ToArray();

    private static Guid[] Ids(JsonElement page) => Items(page).Select(x => x.GetProperty("facilityId").GetGuid()).ToArray();

    private static int Number(JsonElement page, string name) => page.GetProperty(name).GetInt32();

    //---------- Ai được dùng ----------

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T02")]
    public async Task Anonymous_gets_401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");

        await AssertErrorAsync(await client.GetAsync(Url), HttpStatusCode.Unauthorized, "Auth.Unauthorized");
        await AssertErrorAsync(await PostAsync(client, Guid.NewGuid()), HttpStatusCode.Unauthorized, "Auth.Unauthorized");
        await AssertErrorAsync(await client.DeleteAsync($"{Url}/{Guid.NewGuid()}"), HttpStatusCode.Unauthorized, "Auth.Unauthorized");
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T03")]
    public async Task Admin_without_customer_role_gets_403()
    {
        var admin = await SignedInAsync(factory, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

        await AssertErrorAsync(await admin.GetAsync(Url), HttpStatusCode.Forbidden, "Auth.Forbidden");
        await AssertErrorAsync(await PostAsync(admin, Guid.NewGuid()), HttpStatusCode.Forbidden, "Auth.Forbidden");
        await AssertErrorAsync(await admin.DeleteAsync($"{Url}/{Guid.NewGuid()}"), HttpStatusCode.Forbidden, "Auth.Forbidden");
    }

    [Theory]
    [InlineData(RoleKey.Owner)]
    [InlineData(RoleKey.Staff)]
    [Trait("Spec", "TDD-FAVORITE-001/T03")]
    public async Task Owner_and_staff_can_use_it_because_they_are_still_customers(RoleKey role)
    {
        var (client, _) = await CustomerAsync(role);
        var facility = await AddFacilityAsync();

        await AddAsync(client, facility);

        Assert.Equal([facility], Ids(await ListAsync(client)));
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{facility}")).StatusCode);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T16")]
    public async Task Banned_account_loses_access_once_the_permission_cache_is_gone()
    {
        var (client, user) = await CustomerAsync();
        await ListAsync(client); //gọi trước 1 lần để quyền nằm trong cache

        await factory.QueryAsync(db => db.Set<User>().Where(x => x.Id == user.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.Status, UserStatus.Banned)));
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<ICacheService>().RemoveAsync($"permissions:{user.Id}", default);

        await AssertErrorAsync(await client.GetAsync(Url), HttpStatusCode.Forbidden, "Auth.Forbidden");
        await AssertErrorAsync(await PostAsync(client, Guid.NewGuid()), HttpStatusCode.Forbidden, "Auth.Forbidden");
        await AssertErrorAsync(await client.DeleteAsync($"{Url}/{Guid.NewGuid()}"), HttpStatusCode.Forbidden, "Auth.Forbidden");
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T04")]
    public async Task Customers_cannot_see_or_remove_favorites_of_someone_else()
    {
        var (an, anUser) = await CustomerAsync();
        var (binh, _) = await CustomerAsync();
        var facilities = await AddFacilitiesAsync(3);
        await LikeAsync(anUser.Id, EightAm, facilities);

        var binhPage = await ListAsync(binh);
        Assert.Empty(Items(binhPage)); //chưa thích gì thì danh sách rỗng, k phải lỗi (AC-13)
        Assert.Equal((0, 0), (Number(binhPage, "totalCount"), Number(binhPage, "totalPages")));

        await AssertErrorAsync(await binh.DeleteAsync($"{Url}/{facilities[0]}"), HttpStatusCode.NotFound, "Favorite.NotFound");
        Assert.Equal(3, Number(await ListAsync(an), "totalCount"));
    }

    //---------- GET (List) ----------

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T01")]
    public async Task Added_facility_is_listed_as_one_item_with_all_fields()
    {
        var (client, _) = await CustomerAsync();
        var facility = await AddFacilityAsync(x =>
        {
            x.Name = "Sân Cầu Lông Quận 7";
            x.Images.Add(new FacilityImage { ImageUrl = "https://img.test/other.jpg", StorageKey = "1" });
            x.Images.Add(new FacilityImage { ImageUrl = "https://img.test/cover.jpg", StorageKey = "2", IsCover = true, DisplayOrder = 1 });
            for (var number = 1; number <= 6; number++) x.Courts.Add(new Court { Name = $"Sân con {number}" });
        });

        await AddAsync(client, facility);

        var item = Assert.Single(Items(await ListAsync(client))); //6 sân con vẫn chỉ 1 dòng (R3)

        Assert.Equal(facility, item.GetProperty("facilityId").GetGuid());
        Assert.Equal("Sân Cầu Lông Quận 7", item.GetProperty("name").GetString());
        Assert.Equal("12 Nguyễn Văn Linh, Quận 7, TP.HCM", item.GetProperty("address").GetString());
        Assert.Equal("https://img.test/cover.jpg", item.GetProperty("coverImageUrl").GetString());
        Assert.True(item.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T09")]
    public async Task Suspended_facility_stays_listed_can_be_removed_but_not_added_again()
    {
        var (client, _) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await AddAsync(client, facility);
        await SetStatusAsync(facility, FacilityStatus.Inactive);

        var item = Assert.Single(Items(await ListAsync(client)));
        Assert.False(item.GetProperty("isActive").GetBoolean());
        Assert.Equal(JsonValueKind.Null, item.GetProperty("coverImageUrl").ValueKind); //k có ảnh bìa

        //đang thích mà thêm lại => M3, bỏ rồi mới thêm lại => M5
        await AssertErrorAsync(await PostAsync(client, facility), HttpStatusCode.Conflict, "Favorite.AlreadyExists");
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{facility}")).StatusCode);
        await AssertErrorAsync(await PostAsync(client, facility), HttpStatusCode.NotFound, "Favorite.FacilityUnavailable");
        Assert.Empty(Items(await ListAsync(client)));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T10")]
    public async Task Deleted_facility_is_hidden_not_counted_and_cannot_be_removed()
    {
        var (client, user) = await CustomerAsync();
        var facilities = await AddFacilitiesAsync(3);
        await LikeAsync(user.Id, EightAm, facilities);
        await factory.QueryAsync(db => db.Set<Facility>().Where(x => x.Id == facilities[0])
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.IsDeleted, true)));

        var page = await ListAsync(client);

        Assert.Equal(facilities[1..].ToHashSet(), Ids(page).ToHashSet());
        Assert.Equal(2, Number(page, "totalCount"));
        await AssertErrorAsync(await client.DeleteAsync($"{Url}/{facilities[0]}"), HttpStatusCode.NotFound, "Favorite.NotFound");
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T12")]
    public async Task List_is_split_into_pages_with_the_newest_like_first()
    {
        var (client, user) = await CustomerAsync();
        var facilities = await AddFacilitiesAsync(25);
        for (var i = 0; i < facilities.Length; i++)
            await LikeAsync(user.Id, EightAm.AddMinutes(i), facilities[i]);
        var newestFirst = facilities.Reverse().ToArray();

        var first = await ListAsync(client);
        var third = await ListAsync(client, "?page=3");

        Assert.Equal(newestFirst[..10], Ids(first));
        Assert.Equal(newestFirst[20..], Ids(third));
        Assert.Equal((25, 3), (Number(first, "totalCount"), Number(first, "totalPages")));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T12")]
    public async Task Page_size_is_capped_at_100()
    {
        var (client, user) = await CustomerAsync();
        await LikeAsync(user.Id, EightAm, await AddFacilitiesAsync(101));

        var page = await ListAsync(client, "?pageSize=200");

        Assert.Equal(100, Items(page).Length);
        Assert.Equal((100, 101), (Number(page, "pageSize"), Number(page, "totalCount")));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T13")]
    public async Task Same_like_time_is_ordered_by_id_and_odd_paging_is_normalized()
    {
        var (client, user) = await CustomerAsync();
        var sorted = (await AddFacilitiesAsync(3)).OrderBy(x => x.ToString(), StringComparer.Ordinal).ToArray();
        foreach (var id in sorted.Reverse()) //chèn ngược thứ tự để k "ăn may" đúng sẵn
            await LikeAsync(user.Id, EightAm, id);

        var zero = await ListAsync(client, "?page=0&pageSize=0");
        Assert.Equal(sorted, Ids(zero));
        Assert.Equal((1, 10), (Number(zero, "page"), Number(zero, "pageSize")));

        Assert.Equal(100, Number(await ListAsync(client, "?pageSize=500"), "pageSize"));

        var beyond = await ListAsync(client, "?page=99");
        Assert.Empty(Items(beyond));
        Assert.Equal(3, Number(beyond, "totalCount"));

        await AssertErrorAsync(await client.GetAsync($"{Url}?page=abc"), HttpStatusCode.BadRequest, "Common.BadRequest");
    }

    //---------- POST (Add) ----------

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T05")]
    public async Task Add_rejects_every_facility_that_is_not_active()
    {
        var (client, user) = await CustomerAsync();
        var unavailable = new List<Guid> { Guid.NewGuid(), await AddFacilityAsync(x => x.IsDeleted = true) }; //k tồn tại, đã xóa
        foreach (var status in new[] { FacilityStatus.Draft, FacilityStatus.PendingApproval, FacilityStatus.Rejected, FacilityStatus.Inactive })
            unavailable.Add(await AddFacilityAsync(x => x.Status = status));

        foreach (var id in unavailable)
            await AssertErrorAsync(await PostAsync(client, id), HttpStatusCode.NotFound, "Favorite.FacilityUnavailable");

        Assert.False(await factory.QueryAsync(db => db.Set<FavoriteFacility>().IgnoreQueryFilters().AnyAsync(x => x.UserId == user.Id)));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T06")]
    public async Task Adding_twice_is_409_and_keeps_one_item()
    {
        var (client, _) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await AddAsync(client, facility);

        var problem = await JsonAsync(await PostAsync(client, facility), HttpStatusCode.Conflict);

        Assert.Equal("Favorite.AlreadyExists", problem.GetProperty("code").GetString());
        Assert.Equal("Cơ sở đã có trong danh sách yêu thích.", problem.GetProperty("detail").GetString()); //M3
        Assert.Equal([facility], Ids(await ListAsync(client)));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T08")]
    public async Task There_is_no_limit_on_the_number_of_favorites()
    {
        var (client, _) = await CustomerAsync();

        foreach (var id in await AddFacilitiesAsync(101)) await AddAsync(client, id);

        Assert.Equal(101, Number(await ListAsync(client), "totalCount"));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T11")]
    public async Task Adding_again_after_remove_reuses_the_row_and_moves_it_to_the_top()
    {
        var (client, user) = await CustomerAsync();
        var (a, b) = (await AddFacilityAsync(), await AddFacilityAsync());
        await AddAsync(client, a);
        await AddAsync(client, b);
        Assert.Equal([b, a], Ids(await ListAsync(client)));
        var before = await RowAsync(user.Id, a);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{a}")).StatusCode);
        await AddAsync(client, a);

        var page = await ListAsync(client);
        Assert.Equal([a, b], Ids(page));
        Assert.Equal(2, Number(page, "totalCount"));
        var after = await RowAsync(user.Id, a);
        Assert.Equal((before.Id, false), (after.Id, after.IsDeleted));
        Assert.True(after.CreatedAt > (await RowAsync(user.Id, b)).CreatedAt);
    }

    //---------- DELETE (Remove) ----------

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T07")]
    public async Task Remove_soft_deletes_the_row_and_a_second_remove_is_404()
    {
        var (client, user) = await CustomerAsync();
        var facilities = await AddFacilitiesAsync(2);
        await LikeAsync(user.Id, EightAm, facilities);
        var before = await RowAsync(user.Id, facilities[0]);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{facilities[0]}")).StatusCode);

        Assert.Equal([facilities[1]], Ids(await ListAsync(client)));
        var after = await RowAsync(user.Id, facilities[0]);
        Assert.Equal((before.Id, before.CreatedAt, true), (after.Id, after.CreatedAt, after.IsDeleted));
        Assert.True(after.UpdatedAt > before.CreatedAt);

        var problem = await JsonAsync(await client.DeleteAsync($"{Url}/{facilities[0]}"), HttpStatusCode.NotFound);
        Assert.Equal("Favorite.NotFound", problem.GetProperty("code").GetString());
        Assert.Equal("Cơ sở không có trong danh sách yêu thích.", problem.GetProperty("detail").GetString()); //M4
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("DELETE")]
    [Trait("Spec", "TDD-FAVORITE-001/T14")]
    public async Task Add_and_remove_reject_a_malformed_or_empty_id(string method)
    {
        var (client, _) = await CustomerAsync();
        Task<HttpResponseMessage> SendAsync(string id) => client.SendAsync(new HttpRequestMessage(new HttpMethod(method), $"{Url}/{id}"));

        await AssertErrorAsync(await SendAsync("abc"), HttpStatusCode.BadRequest, "Common.BadRequest");

        var problem = await JsonAsync(await SendAsync(Guid.Empty.ToString()), HttpStatusCode.UnprocessableEntity);
        Assert.Equal("Validation.Failed", problem.GetProperty("code").GetString());
        var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
        Assert.Equal("facilityId", error.GetProperty("field").GetString());
        Assert.Equal("Favorite.FacilityIdRequired", error.GetProperty("code").GetString());
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T17")]
    public async Task Remove_from_a_foreign_origin_is_rejected_and_keeps_the_favorite()
    {
        var (client, user) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await LikeAsync(user.Id, EightAm, facility);
        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", "http://evil.example");

        await AssertErrorAsync(await client.DeleteAsync($"{Url}/{facility}"), HttpStatusCode.Forbidden, "Common.OriginNotAllowed");

        Assert.False((await RowAsync(user.Id, facility)).IsDeleted);
    }

    //---------- Đồng thời và rollback ----------

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T15")]
    public async Task Two_first_adds_at_the_same_time_give_one_204_and_one_409()
    {
        var (client, user) = await CustomerAsync();
        var facility = await AddFacilityAsync();

        //test chèn trước 1 dòng y hệt rồi rollback => cả 2 INSERT phải đứng chờ ở unique index
        var responses = await RaceAsync(() => PostAsync(client, facility), "INSERT INTO favorite_facilities%", db =>
        {
            db.Add(new FavoriteFacility { UserId = user.Id, FacilityId = facility });
            return db.SaveChangesAsync();
        });

        await AssertOneWinnerAsync(responses, HttpStatusCode.Conflict, "Favorite.AlreadyExists");
        Assert.False((await RowAsync(user.Id, facility)).IsDeleted);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T15")]
    public async Task Two_restores_at_the_same_time_give_one_204_and_one_409()
    {
        var (client, user) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await LikeAsync(user.Id, EightAm, facility);
        await client.DeleteAsync($"{Url}/{facility}");
        var before = await RowAsync(user.Id, facility);

        var responses = await RaceAsync(() => PostAsync(client, facility), "UPDATE favorite_facilities%", db => LockRowsAsync(db, user.Id));

        await AssertOneWinnerAsync(responses, HttpStatusCode.Conflict, "Favorite.AlreadyExists");
        var after = await RowAsync(user.Id, facility);
        Assert.Equal((before.Id, false), (after.Id, after.IsDeleted));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T15")]
    public async Task Two_removes_at_the_same_time_give_one_204_and_one_404()
    {
        var (client, user) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await LikeAsync(user.Id, EightAm, facility);

        var responses = await RaceAsync(() => client.DeleteAsync($"{Url}/{facility}"), "UPDATE favorite_facilities%", db => LockRowsAsync(db, user.Id));

        await AssertOneWinnerAsync(responses, HttpStatusCode.NotFound, "Favorite.NotFound");
        Assert.True((await RowAsync(user.Id, facility)).IsDeleted);
    }

    private static Task<int> LockRowsAsync(AppDbContext db, Guid userId)
        => db.Database.ExecuteSqlAsync($"SELECT 1 FROM favorite_facilities WHERE user_id = {userId} FOR UPDATE");

    //Test giữ khóa trước, đợi tới khi CẢ 2 request cùng kẹt ở câu ghi rồi mới thả => chắc chắn chạy đồng thời
    private async Task<HttpResponseMessage[]> RaceAsync(Func<Task<HttpResponseMessage>> send, string blockedSql, Func<AppDbContext, Task<int>> block)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await block(db);

        var requests = new[] { send(), send() };

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (await factory.QueryAsync(other => other.Database.SqlQuery<int>(
                   $"SELECT count(*)::int AS \"Value\" FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND query LIKE {blockedSql}")
               .SingleAsync()) < requests.Length)
            await Task.Delay(50, timeout.Token);

        await transaction.RollbackAsync();
        return await Task.WhenAll(requests);
    }

    private static async Task AssertOneWinnerAsync(HttpResponseMessage[] responses, HttpStatusCode loserStatus, string loserCode)
    {
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.NoContent);
        await AssertErrorAsync(Assert.Single(responses, x => x.StatusCode != HttpStatusCode.NoContent), loserStatus, loserCode);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T19")]
    public async Task Concurrency_conflict_after_the_update_is_409_and_rolls_back()
    {
        var (_, user) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await LikeAsync(user.Id, EightAm, facility);
        var before = await RowAsync(user.Id, facility);

        await using var api = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddScoped<FavoriteFacilityRepository>();
            services.AddScoped<IFavoriteFacilityRepository, ConflictAfterUpdateRepository>();
        }));
        var client = await SignedInAsync(api, user.Email, Password);

        await AssertErrorAsync(await client.DeleteAsync($"{Url}/{facility}"), HttpStatusCode.Conflict, "Common.ConcurrencyConflict");

        var after = await RowAsync(user.Id, facility);
        Assert.Equal((false, before.UpdatedAt), (after.IsDeleted, after.UpdatedAt));
    }

    //T19 dùng repository giả nên chưa chạm tới đoạn dịch lỗi trong SoftDeleteAsync
    //Ở đây để chính PostgreSQL báo deadlock (mã 40P01) bằng 1 trigger chỉ áp dụng cho cơ sở của test này
    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T19")]
    public async Task Deadlock_reported_by_postgres_is_409_and_rolls_back()
    {
        var (client, user) = await CustomerAsync();
        var facility = await AddFacilityAsync();
        await LikeAsync(user.Id, EightAm, facility);
        await factory.QueryAsync(db => db.Database.ExecuteSqlRawAsync(
            "CREATE FUNCTION test_deadlock() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'deadlock' USING ERRCODE = '40P01'; END $$; " +
            $"CREATE TRIGGER test_deadlock AFTER UPDATE ON favorite_facilities FOR EACH ROW WHEN (NEW.facility_id = '{facility}') EXECUTE FUNCTION test_deadlock();"));

        await AssertErrorAsync(await client.DeleteAsync($"{Url}/{facility}"), HttpStatusCode.Conflict, "Common.ConcurrencyConflict");

        Assert.False((await RowAsync(user.Id, facility)).IsDeleted);
    }

    //Chạy câu UPDATE thật rồi mới báo xung đột => kiểm được là transaction có rollback hay k
    private sealed class ConflictAfterUpdateRepository(FavoriteFacilityRepository inner) : IFavoriteFacilityRepository
    {
        public async Task<bool> SoftDeleteAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
        {
            Assert.True(await inner.SoftDeleteAsync(userId, facilityId, now, cancellationToken));
            throw new ConcurrencyConflictException();
        }

        public Task<(IReadOnlyList<FavoriteFacilityItem> Items, int TotalCount)> GetPageAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<FacilityStatus?> GetFacilityStatusAsync(Guid facilityId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<FavoriteFacility?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Add(FavoriteFacility entity) => throw new NotSupportedException();
        public void Remove(FavoriteFacility entity) => throw new NotSupportedException();
    }
}
