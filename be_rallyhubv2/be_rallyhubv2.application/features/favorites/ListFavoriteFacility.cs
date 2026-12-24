using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.application.features.favorites;

//Query + Handler
//So với ListPlatformConfigs thì ở đây k có Validator: vì API này chỉ nhận page, pageSize mà 2 thằng đó PaginationRequest đã tự chỉnh về đúng khoảng rồi

//Ở đây dùng record để đóng gói nhanh dữ liệu nếu k có hành vi riêng
//IQuery => chỉ đọc nên TransactionBehavior sẽ bỏ qua, k mở transaction
public sealed record ListFavoriteFacilityQuery(
    PaginationRequest Pagination
) : IQuery<PagedResult<FavoriteFacilityResponse>>;

//MediatR nhìn vào IQueryHandler<Query, Response> để biết: ai gửi ListFavoriteFacilityQuery thì gọi thằng này
public sealed class ListFavoriteFacilityHandler(
    ICurrentUser currentUser,               //cho biết ai đang đăng nhập
    IFavoriteFacilityRepository favorites)  //chỉ biết interface, còn EF Core nằm ở infrastructure
    : IQueryHandler<ListFavoriteFacilityQuery, PagedResult<FavoriteFacilityResponse>>
{
    public async Task<Result<PagedResult<FavoriteFacilityResponse>>> Handle(ListFavoriteFacilityQuery request, CancellationToken cancellationToken)
    {
        //Bước 1: lấy người đang đăng nhập
        //UserId k nhận từ client, vì nếu cho client gửi thì An xem được danh sách của Bình => vi phạm R2
        //"is not { } userId": null thì trả lỗi, còn có giá trị thì gán luôn vào biến userId
        if (currentUser.UserId is not { } userId)
            return Result<PagedResult<FavoriteFacilityResponse>>.Failure(CommonErrors.Unauthorized);

        //Bước 2: nhờ repository lấy 1 trang, trả ra 1 cặp (danh sách của trang đó, tổng số dòng)
        var paging = request.Pagination;
        var (items, totalCount) = await favorites.GetPageAsync(userId, paging.Skip, paging.PageSize, cancellationToken);

        //Bước 3: đổi từng dòng sang DTO rồi bọc vào PagedResult (TotalPages, HasNextPage nó tự tính)
        //danh sách rỗng vẫn là Success => 200 với items: []
        var page = new PagedResult<FavoriteFacilityResponse>(items.Select(ToResponse).ToArray(), paging.Page, paging.PageSize, totalCount);

        return Result<PagedResult<FavoriteFacilityResponse>>.Success(page);
    }

    private static FavoriteFacilityResponse ToResponse(FavoriteFacilityItem item)
        => new(item.FacilityId, item.Name, item.Address, item.CoverImageUrl, item.IsActive);
}
