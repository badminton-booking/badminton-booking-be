using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.tests.integration.support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

public class FavoriteApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private async Task<(HttpClient Client, Guid UserId)> LoginAsync(RoleKey role = RoleKey.Customer)
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        const string password = "Test-password-123";
        var user = await factory.AddUserAsync(email, password, UserStatus.Verified);
        if (role != RoleKey.Customer)
        {
            await factory.QueryAsync(async db =>
            {
                var roleId = await db.Set<Role>().Where(r => r.RoleKey == role).Select(r => r.Id).SingleAsync();
                if (role == RoleKey.Admin)
                    await db.UserRoles.Where(r => r.UserId == user.Id).ExecuteDeleteAsync();
                db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId });
                return await db.SaveChangesAsync();
            });
        }
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        login.EnsureSuccessStatusCode();
        return (client, user.Id);
    }

    private async Task<Guid> ActiveFacilityAsync()
    {
        var scenario = await BookingScenario.CreateAsync(factory.Services);
        await factory.QueryAsync(db => db.Facilities.Where(f => f.Id == scenario.FacilityId)
            .ExecuteUpdateAsync(update => update.SetProperty(f => f.Status, FacilityStatus.Active)));
        return scenario.FacilityId;
    }

    private static async Task AssertProblemAsync(HttpClient client, Guid id, HttpStatusCode status, string code)
    {
        using var response = await client.PostAsync($"/api/v1/favorites/{id}", null);
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, problem.GetProperty("code").GetString());
    }

    private static async Task AddAsync(HttpClient client, Guid id)
    {
        using var response = await client.PostAsync($"/api/v1/favorites/{id}", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T02")]
    public async Task Anonymous_post_requires_login()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        await AssertProblemAsync(client, Guid.NewGuid(), HttpStatusCode.Unauthorized, "Auth.Unauthorized");
    }

    [Theory, Trait("Spec", "TDD-FAVORITE-001/T03")]
    [InlineData(RoleKey.Admin)]
    [InlineData(RoleKey.Owner)]
    [InlineData(RoleKey.Staff)]
    public async Task Admin_alone_is_denied_but_owner_or_staff_with_customer_can_add(RoleKey role)
    {
        var (client, _) = await LoginAsync(role);
        var id = await ActiveFacilityAsync();
        if (role == RoleKey.Admin)
            await AssertProblemAsync(client, id, HttpStatusCode.Forbidden, "Auth.Forbidden");
        else
            await AddAsync(client, id);
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T14")]
    public async Task Malformed_id_fails_binding_and_empty_guid_fails_validation()
    {
        var (client, _) = await LoginAsync();
        using var malformed = await client.PostAsync("/api/v1/favorites/abc", null);
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        var badRequest = await malformed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Common.BadRequest", badRequest.GetProperty("code").GetString());

        using var empty = await client.PostAsync($"/api/v1/favorites/{Guid.Empty}", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
        var invalid = await empty.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Favorite.FacilityIdRequired", invalid.GetProperty("errors")[0].GetProperty("code").GetString());
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T01"), Trait("Spec", "TDD-FAVORITE-001/T06")]
    public async Task Retrying_post_keeps_one_row_for_the_facility_regardless_of_court_count()
    {
        var (client, userId) = await LoginAsync();
        var id = await ActiveFacilityAsync();
        await factory.QueryAsync(db =>
        {
            // BookingScenario đã tạo hai sân.
            for (var i = 3; i <= 6; i++)
                db.Courts.Add(new Court { FacilityId = id, Name = $"Court {i}" });
            db.FacilityImages.Add(new FacilityImage
            {
                FacilityId = id,
                ImageUrl = "https://example.com/cover.jpg",
                StorageKey = id.ToString(),
                IsCover = true
            });
            return db.SaveChangesAsync();
        });

        await AddAsync(client, id);
        await AssertProblemAsync(client, id, HttpStatusCode.Conflict, "Favorite.AlreadyExists");
        var row = await factory.QueryAsync(db => db.FavoriteFacilities.IgnoreQueryFilters()
            .SingleAsync(f => f.UserId == userId));
        Assert.Equal(id, row.FacilityId);
        Assert.False(row.IsDeleted);
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T09")]
    public async Task Inactive_facility_conflicts_before_removal_and_is_unavailable_afterwards()
    {
        var (client, userId) = await LoginAsync();
        var id = await ActiveFacilityAsync();
        await AddAsync(client, id);
        await factory.QueryAsync(db => db.Facilities.Where(f => f.Id == id)
            .ExecuteUpdateAsync(u => u.SetProperty(f => f.Status, FacilityStatus.Inactive)));
        await AssertProblemAsync(client, id, HttpStatusCode.Conflict, "Favorite.AlreadyExists");

        await factory.QueryAsync(db => db.FavoriteFacilities.Where(f => f.UserId == userId && f.FacilityId == id)
            .ExecuteUpdateAsync(u => u.SetProperty(f => f.IsDeleted, true)));
        await AssertProblemAsync(client, id, HttpStatusCode.NotFound, "Favorite.FacilityUnavailable");
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T16")]
    public async Task Banned_customer_loses_permission_after_cache_invalidation()
    {
        var (client, userId) = await LoginAsync();
        var id = await ActiveFacilityAsync();
        await AddAsync(client, id);
        await factory.QueryAsync(db => db.Users.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Status, UserStatus.Banned)));
        await using var scope = factory.Services.CreateAsyncScope();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();
        await cache.RemoveAsync($"permissions:{userId}", CancellationToken.None);

        await AssertProblemAsync(client, id, HttpStatusCode.Forbidden, "Auth.Forbidden");
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T08")]
    public async Task Customer_can_add_more_than_one_hundred_facilities()
    {
        var (client, userId) = await LoginAsync();
        var first = await ActiveFacilityAsync();
        var ids = await factory.QueryAsync(async db =>
        {
            var ownerId = await db.Facilities.Where(f => f.Id == first).Select(f => f.OwnerProfileId).SingleAsync();
            var facilities = Enumerable.Range(1, 100).Select(i => new Facility
            {
                OwnerProfileId = ownerId,
                Name = $"Facility {i}",
                AddressLine = $"{i} Test",
                District = "1",
                Province = "HCM",
                Status = FacilityStatus.Active
            }).ToArray();
            db.Facilities.AddRange(facilities);
            await db.SaveChangesAsync();
            return facilities.Select(f => f.Id).Prepend(first).ToArray();
        });

        foreach (var id in ids)
            await AddAsync(client, id);

        Assert.Equal(101, await factory.QueryAsync(db => db.FavoriteFacilities.CountAsync(f => f.UserId == userId)));
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T11")]
    public async Task Readding_preserves_id_and_moves_timestamp_past_second_favorite()
    {
        var (client, userId) = await LoginAsync();
        var a = await ActiveFacilityAsync();
        var b = await ActiveFacilityAsync();
        Task<FavoriteFacility> ReadAsync(Guid id) => factory.QueryAsync(db => db.FavoriteFacilities
            .SingleAsync(f => f.UserId == userId && f.FacilityId == id));

        await AddAsync(client, a);
        var original = await ReadAsync(a);
        await Task.Delay(TimeSpan.FromSeconds(1));
        await AddAsync(client, b);
        var second = await ReadAsync(b);
        await factory.QueryAsync(db => db.FavoriteFacilities.Where(f => f.Id == original.Id)
            .ExecuteUpdateAsync(u => u.SetProperty(f => f.IsDeleted, true)));
        await AddAsync(client, a);

        var restored = await ReadAsync(a);
        Assert.Equal(original.Id, restored.Id);
        Assert.True(restored.CreatedAt > second.CreatedAt);
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T15")]
    public async Task Concurrent_add_and_restore_keep_one_row_per_customer()
    {
        var (client, userId) = await LoginAsync();
        var facilityId = await ActiveFacilityAsync();
        var url = $"/api/v1/favorites/{facilityId}";

        async Task<FavoriteFacility> RaceAsync()
        {
            var responses = await Task.WhenAll(client.PostAsync(url, null), client.PostAsync(url, null));
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
            var conflict = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
            var problem = await conflict.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Favorite.AlreadyExists", problem.GetProperty("code").GetString());
            return await factory.QueryAsync(db => db.FavoriteFacilities.IgnoreQueryFilters().AsNoTracking()
                .SingleAsync(f => f.UserId == userId && f.FacilityId == facilityId));
        }

        var added = await RaceAsync();
        Assert.False(added.IsDeleted);
        await factory.QueryAsync(db => db.FavoriteFacilities.Where(f => f.Id == added.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(f => f.IsDeleted, true)
                .SetProperty(f => f.CreatedAt, DateTimeOffset.UnixEpoch)));

        var (other, _) = await LoginAsync();
        using var otherResponse = await other.PostAsync(url, null);
        Assert.Equal(HttpStatusCode.NoContent, otherResponse.StatusCode);

        var restored = await RaceAsync();
        Assert.Equal(added.Id, restored.Id);
        Assert.False(restored.IsDeleted);
        Assert.True(restored.CreatedAt > DateTimeOffset.UnixEpoch);
        Assert.Equal(restored.CreatedAt, restored.UpdatedAt);
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T05")]
    public async Task Unavailable_facilities_cannot_be_added()
    {
        var (client, userId) = await LoginAsync();
        var facilityId = await ActiveFacilityAsync();
        foreach (var status in new[] { FacilityStatus.Draft, FacilityStatus.PendingApproval,
                     FacilityStatus.Rejected, FacilityStatus.Inactive })
        {
            var id = await ActiveFacilityAsync();
            await factory.QueryAsync(db => db.Facilities.Where(f => f.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(f => f.Status, status)));
            await AssertProblemAsync(client, id, HttpStatusCode.NotFound, "Favorite.FacilityUnavailable");
        }
        await factory.QueryAsync(db => db.Facilities.Where(f => f.Id == facilityId)
            .ExecuteUpdateAsync(update => update.SetProperty(f => f.IsDeleted, true)));

        foreach (var id in new[] { facilityId, Guid.NewGuid() })
        {
            await AssertProblemAsync(client, id, HttpStatusCode.NotFound, "Favorite.FacilityUnavailable");
        }

        Assert.False(await factory.QueryAsync(db => db.FavoriteFacilities.IgnoreQueryFilters()
            .AnyAsync(f => f.UserId == userId)));
    }
}
