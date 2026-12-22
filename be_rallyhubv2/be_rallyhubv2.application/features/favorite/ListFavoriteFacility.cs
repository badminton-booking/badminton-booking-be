using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.application.features.favorite;

public sealed record ListFavoriteFacilityQuery(PaginationRequest Pagination) : IQuery<PagedResult<FavoriteFacilityResponse>>;
// Tại sao ở đây lại dùng record thay vì class? vì đơn giản nó chỉ thực hiện việc đóng gói dữ liệu nên k có hành vi riêng => thuận kiện cho việc cachekey và viết test hơn

//IQuery<T> ở đây mang ý nghĩa là gì? nó nói là "Đây chỉ là câu hỏi đọc dữ liệu thôi còn câu trả lời sẽ là Result<T>"

//MediatR nó sẽ dụa vào cái nhãn đó lần ra được Handler(nếu ta soi kỹ vô IQuery ta thấy nó là điều kiện cho phần IQueryHandler mà nó là lớp implement của class handler nên nguyên lý chúng tìm ra nhau thực ra qua các lớp contract của nhau có sự liên kết)


//với validator và handler thì nên là class vì chúng 
public sealed class ListFavoriteFacilityHandler(ICurrentUser currentUser, IFavoriteFacilityRepository favorites) : IQueryHandler<ListFavoriteFacilityQuery, PagedResult<FavoriteFacilityResponse>>
{
    //ICurrentUser, IFavoriteFacilityRepository ở constructor là "công cụ" do DI tiêm vào; còn request + cancellationToken ở Handle là dữ liệu riêng của lần gọi này
    public async Task<Result<PagedResult<FavoriteFacilityResponse>>> Handle(ListFavoriteFacilityQuery request, CancellationToken cancellationToken)
    {
        //Bước 1: lấy người đang đăng nhập. UserId là Guid? (có thể null) nên phải kiểm
        //"is not { } userId" = nếu null thì vào nhánh lỗi, còn có giá trị thì gán luôn vào biến userId kiểu Guid
        //UserId KHÔNG nhận từ client (nếu cho client gửi thì người này xem được danh sách của người khác => vi phạm R2)
        //endpoint đã có RequirePermission rồi nhưng handler vẫn kiểm lại để không phụ thuộc vào việc endpoint có cấu hình đúng hay không
        if (currentUser.UserId is not { } userId)
            return Result<PagedResult<FavoriteFacilityResponse>>.Failure(CommonErrors.Unauthorized);

        //Bước 2: hỏi repository, truyền userId để chỉ lấy dữ liệu của chính chủ
        //Skip = số dòng bỏ qua = (Page - 1) * PageSize, đã được PaginationRequest tính sẵn (page, pageSize cũng đã được chuẩn hóa ở đó)
        //Repository trả 1 cặp (danh sách của trang này, tổng số dòng), "var (a, b)" là cú pháp tách cặp thành 2 biến
        var paging = request.Pagination;
        var (items, totalCount) = await favorites.GetPageAsync(userId, paging.Skip, paging.PageSize, cancellationToken);

        //Bước 3: đổi từ FavoriteFacilityItem (kiểu của domain) sang FavoriteFacilityResponse (DTO trả cho client)
        //không cho repository trả thẳng DTO vì domain không được tham chiếu application (luật phụ thuộc một chiều)
        var responses = items
            .Select(x => new FavoriteFacilityResponse(x.FacilityId, x.Name, x.Address, x.CoverImageUrl, x.IsActive))
            .ToArray();

        //Bước 4: đóng gói thành PagedResult (nó tự tính TotalPages, HasNextPage...) rồi bọc trong Result.Success
        //handler không gọi SaveChanges (đây là query chỉ đọc) và không ném exception cho lỗi nghiệp vụ
        return Result<PagedResult<FavoriteFacilityResponse>>.Success(
            new PagedResult<FavoriteFacilityResponse>(responses, paging.Page, paging.PageSize, totalCount));
    }
}
//ở class handler bạn sẽ thấy có 1 interface đặc biệt IQueryHandler<TQuery, TResponse> : là 1 cái constract nói là Tôi sẽ xử lý query loại này, ai gửi yêu cầu mà đúng loại tui làm được thì tôi sẽ được gọi để xử lý avf xử lý xong tôi sẽ trả ra kết quả là TResponse 
//Khi khởi động ứng dụn thi MediatR cũng quét qua tháy những module nào đang có kiểu này thì có vô đăng ký nó đến lúc cần chỉ cần gióng theo