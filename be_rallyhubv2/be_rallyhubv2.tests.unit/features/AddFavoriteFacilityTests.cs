using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorites;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.tests.unit.features.identity;

namespace be_rallyhubv2.tests.unit.features;

public class AddFavoriteFacilityTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid FacilityId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 3, 0, 0, TimeSpan.Zero);
    private readonly FakeFavoriteFacilityRepository _repository = new() { Status = FacilityStatus.Active };

    private Task<Result> HandleAsync(Guid? userId)
        => new AddFavoriteFacilityHandler(new FakeCurrentUser(userId), _repository, new FixedTimeProvider(Now))
            .Handle(new AddFavoriteFacilityCommand(FacilityId), CancellationToken.None);

    private async Task AssertFailsWithoutWritingAsync(string code)
    {
        var result = await HandleAsync(UserId);

        Assert.Equal(code, Assert.Single(result.Errors).Code);
        Assert.Empty(_repository.Added);
        Assert.Null(_repository.RestoreCall);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task First_like_inserts_a_row_for_the_current_user()
    {
        var result = await HandleAsync(UserId);

        Assert.True(result.IsSuccess);
        Assert.Equal((UserId, FacilityId), _repository.FindCall);
        var added = Assert.Single(_repository.Added);
        Assert.Equal((UserId, FacilityId), (added.UserId, added.FacilityId));
        Assert.Null(_repository.RestoreCall);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Liking_again_restores_the_old_row_instead_of_inserting()
    {
        _repository.Existing = new FavoriteFacility { IsDeleted = true };
        _repository.RestoreResult = true;

        var result = await HandleAsync(UserId);

        Assert.True(result.IsSuccess);
        Assert.Equal((UserId, FacilityId, Now), _repository.RestoreCall);
        Assert.Empty(_repository.Added);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Restore_lost_to_another_request_is_already_exists()
    {
        _repository.Existing = new FavoriteFacility { IsDeleted = true };
        _repository.RestoreResult = false;

        var result = await HandleAsync(UserId);

        Assert.Equal("Favorite.AlreadyExists", Assert.Single(result.Errors).Code);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Missing_facility_is_unavailable()
    {
        _repository.Status = null;

        await AssertFailsWithoutWritingAsync("Favorite.FacilityUnavailable");
    }

    [Theory]
    [InlineData(FacilityStatus.Active)]
    [InlineData(FacilityStatus.Inactive)] //đang thích rồi cơ sở mới tạm ngưng: vẫn là M3 chứ k phải M5
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Visible_favorite_is_already_exists_whatever_the_facility_status(FacilityStatus status)
    {
        _repository.Status = status;
        _repository.Existing = new FavoriteFacility();

        await AssertFailsWithoutWritingAsync("Favorite.AlreadyExists");
    }

    [Theory]
    [InlineData(false)] //chưa từng thích
    [InlineData(true)]  //từng thích rồi bỏ
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Facility_that_is_not_active_is_unavailable(bool removedBefore)
    {
        _repository.Status = FacilityStatus.Inactive;
        _repository.Existing = removedBefore ? new FavoriteFacility { IsDeleted = true } : null;

        await AssertFailsWithoutWritingAsync("Favorite.FacilityUnavailable");
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Anonymous_is_unauthorized_and_the_repository_is_not_called()
    {
        var result = await HandleAsync(null);

        Assert.Equal("Auth.Unauthorized", Assert.Single(result.Errors).Code);
        Assert.Null(_repository.FindCall);
        Assert.Empty(_repository.Added);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T14")]
    public void Validator_rejects_an_empty_guid()
    {
        var result = new AddFavoriteFacilityValidator().Validate(new AddFavoriteFacilityCommand(Guid.Empty));

        Assert.Equal("Favorite.FacilityIdRequired", Assert.Single(result.Errors).ErrorCode);
    }
}
