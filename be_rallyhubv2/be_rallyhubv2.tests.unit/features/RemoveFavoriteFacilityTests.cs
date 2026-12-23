using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorite;

namespace be_rallyhubv2.tests.unit.features;

public class RemoveFavoriteFacilityTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid FacilityId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 3, 0, 0, TimeSpan.Zero);
    private readonly FakeFavoriteFacilityRepository _repository = new();

    private Task<Result> HandleAsync(Guid? userId)
        => new RemoveFavoriteFacilityHandler(new FakeCurrentUser(userId), _repository, new FixedTimeProvider(Now))
            .Handle(new RemoveFavoriteFacilityCommand(FacilityId), CancellationToken.None);

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task One_row_removed_is_success_with_current_user_and_clock()
    {
        _repository.SoftDeleteResult = true;

        var result = await HandleAsync(UserId);

        Assert.True(result.IsSuccess);
        Assert.Equal((UserId, FacilityId, Now), _repository.SoftDeleteCall);
    }

    [Fact]
    public async Task Zero_rows_removed_is_Favorite_NotFound()
    {
        _repository.SoftDeleteResult = false;

        var result = await HandleAsync(UserId);

        Assert.Equal("Favorite.NotFound", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public async Task Anonymous_is_unauthorized_and_repository_is_not_called()
    {
        var result = await HandleAsync(null);

        Assert.Equal("Auth.Unauthorized", Assert.Single(result.Errors).Code);
        Assert.Null(_repository.SoftDeleteCall);
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T14")]
    public void Validator_rejects_an_empty_guid()
    {
        var result = new RemoveFavoriteFacilityValidator().Validate(new RemoveFavoriteFacilityCommand(Guid.Empty));

        Assert.Equal("Favorite.FacilityIdRequired", Assert.Single(result.Errors).ErrorCode);
    }
}
