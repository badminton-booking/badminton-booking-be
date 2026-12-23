using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorite;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.tests.unit.features;

public class ListFavoriteFacilityTest
{
    private static readonly Guid UserId = Guid.NewGuid();
    private readonly FakeFavoriteFacilityRepository _repository = new();

    private Task<Result<PagedResult<FavoriteFacilityResponse>>> HandleAsync(Guid? userId, PaginationRequest paging)
        => new ListFavoriteFacilityHandler(new FakeCurrentUser(userId), _repository)
            .Handle(new ListFavoriteFacilityQuery(paging), CancellationToken.None);

    [Fact]
    [Trait("Spec", "TDD-FAVORITE-001/T18")]
    public async Task Pages_by_current_user_and_maps_each_item()
    {
        var facilityId = Guid.NewGuid();
        _repository.PageItems = [new FavoriteFacilityItem(facilityId, "Sân Quận 7", "12 Nguyễn Văn Linh, Quận 7, TP.HCM", null, false)];
        _repository.PageTotal = 25;

        var result = await HandleAsync(UserId, new PaginationRequest { Page = 3, PageSize = 10 });

        Assert.Equal((UserId, 20, 10), _repository.PageCall);   //trang 3 => bỏ (3-1)*10 = 20 dòng, lấy 10
        Assert.Equal(25, result.Value.TotalCount);
        Assert.Equal(3, result.Value.TotalPages);
        var item = Assert.Single(result.Value.Items);
        Assert.Equal(facilityId, item.FacilityId);
        Assert.False(item.IsActive);
        Assert.Null(item.CoverImageUrl);
    }

    [Fact]
    public async Task Empty_list_is_success_with_zero_pages()
    {
        var result = await HandleAsync(UserId, new PaginationRequest());

        Assert.True(result.IsSuccess);   //rỗng không phải lỗi
        Assert.Empty(result.Value.Items);
        Assert.Equal(0, result.Value.TotalPages);
    }

    [Fact]
    public async Task Anonymous_is_unauthorized_and_repository_is_not_called()
    {
        var result = await HandleAsync(null, new PaginationRequest());

        Assert.Equal("Auth.Unauthorized", Assert.Single(result.Errors).Code);
        Assert.Null(_repository.PageCall);
    }
}
