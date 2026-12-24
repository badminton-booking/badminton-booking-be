using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorites;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.tests.unit.features;

public class ListFavoriteFacilityTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private readonly FakeFavoriteFacilityRepository _repository = new();

    private Task<Result<PagedResult<FavoriteFacilityResponse>>> HandleAsync(Guid? userId, PaginationRequest paging)
        => new ListFavoriteFacilityHandler(new FakeCurrentUser(userId), _repository)
            .Handle(new ListFavoriteFacilityQuery(paging), CancellationToken.None);

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Asks_for_the_page_of_the_current_user_and_maps_every_field()
    {
        var facilityId = Guid.NewGuid();
        _repository.PageItems = [new FavoriteFacilityItem(facilityId, "Sân Quận 7", "12 Nguyễn Văn Linh, Quận 7, TP.HCM", "https://img.test/a.jpg", true)];
        _repository.PageTotal = 25;

        var result = await HandleAsync(UserId, new PaginationRequest { Page = 3, PageSize = 10 });

        Assert.Equal((UserId, 20, 10), _repository.PageCall); //trang 3 => bỏ qua 20 dòng đầu, lấy 10
        Assert.Equal(
            new FavoriteFacilityResponse(facilityId, "Sân Quận 7", "12 Nguyễn Văn Linh, Quận 7, TP.HCM", "https://img.test/a.jpg", true),
            Assert.Single(result.Value.Items)); //record so sánh theo giá trị nên so 1 lần là đủ 5 trường
        Assert.Equal((3, 10, 25, 3), (result.Value.Page, result.Value.PageSize, result.Value.TotalCount, result.Value.TotalPages));
    }

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Anonymous_is_unauthorized_and_the_repository_is_not_called()
    {
        var result = await HandleAsync(null, new PaginationRequest());

        Assert.Equal("Auth.Unauthorized", Assert.Single(result.Errors).Code);
        Assert.Null(_repository.PageCall);
    }
}
