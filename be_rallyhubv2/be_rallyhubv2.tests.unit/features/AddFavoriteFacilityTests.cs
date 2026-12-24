using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorite;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.tests.unit.features;

public class AddFavoriteFacilityTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _facilityId = Guid.NewGuid();
    private readonly FakeFavoriteFacilityRepository _repository = new();

    private Task<Result> HandleAsync() =>
        new AddFavoriteFacilityHandler(new CurrentUser(_userId), _repository, TimeProvider.System)
            .Handle(new AddFavoriteFacilityCommand(_facilityId), CancellationToken.None);

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T14")]
    public void Validator_requires_a_non_empty_facility_id()
    {
        var validator = new AddFavoriteFacilityValidator();
        var result = validator.Validate(new AddFavoriteFacilityCommand(Guid.Empty));

        Assert.Equal("Favorite.FacilityIdRequired", Assert.Single(result.Errors).ErrorCode);
        Assert.True(validator.Validate(new AddFavoriteFacilityCommand(_facilityId)).IsValid);
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T01")]
    public async Task New_favorite_belongs_to_current_user()
    {
        var result = await HandleAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal((_userId, _facilityId), _repository.Lookup);
        var added = Assert.Single(_repository.Added);
        Assert.Equal(_userId, added.UserId);
        Assert.Equal(_facilityId, added.FacilityId);
        Assert.False(added.IsDeleted);
        Assert.Null(_repository.Restore);
    }

    [Fact, Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Missing_facility_stops_before_favorite_lookup()
    {
        _repository.Status = null;

        var result = await HandleAsync();

        Assert.Equal("Favorite.FacilityUnavailable", Assert.Single(result.Errors).Code);
        Assert.Equal(_facilityId, _repository.StatusLookup);
        Assert.Null(_repository.Lookup);
        Assert.Empty(_repository.Added);
        Assert.Null(_repository.Restore);
    }

    [Theory, Trait("Spec", "TDD-FAVORITE-001/T18"), Trait("Spec", "TDD-FAVORITE-001/T09")]
    [InlineData(FacilityStatus.Active, false, "Favorite.AlreadyExists")]
    [InlineData(FacilityStatus.Inactive, false, "Favorite.AlreadyExists")]
    [InlineData(FacilityStatus.Inactive, true, "Favorite.FacilityUnavailable")]
    public async Task Existing_row_and_facility_status_determine_error(
        FacilityStatus status, bool deleted, string code)
    {
        _repository.Status = status;
        _repository.Existing = new FavoriteFacility { IsDeleted = deleted };

        var result = await HandleAsync();

        Assert.Equal(code, Assert.Single(result.Errors).Code);
        Assert.Equal((_userId, _facilityId), _repository.Lookup);
        Assert.Empty(_repository.Added);
        Assert.Null(_repository.Restore);
    }

    [Theory, Trait("Spec", "TDD-FAVORITE-001/T18")]
    [InlineData(1)]
    [InlineData(0)]
    public async Task Restore_only_succeeds_if_one_row_was_updated(int updated)
    {
        _repository.Existing = new FavoriteFacility { IsDeleted = true };
        _repository.RestoredRows = updated;

        var result = await HandleAsync();

        Assert.Equal((_userId, _facilityId), _repository.Lookup);
        Assert.Equal((_userId, _facilityId), _repository.Restore);
        Assert.Empty(_repository.Added);
        Assert.Equal(updated == 1, result.IsSuccess);
        if (updated == 0)
            Assert.Equal("Favorite.AlreadyExists", Assert.Single(result.Errors).Code);
    }

    private sealed record CurrentUser(Guid? UserId) : ICurrentUser
    {
        public bool IsAuthenticated => UserId.HasValue;
    }
}
