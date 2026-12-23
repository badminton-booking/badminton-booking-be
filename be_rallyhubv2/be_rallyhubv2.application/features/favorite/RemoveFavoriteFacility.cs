using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.favorite;
//CQRS: chia thông điệp theo mục đích
//Phân biệt Query - Command:
/*
 *                  Command                  Query
 * Mục đích:     Thay đổi data           Chỉ đọc - ReadOnly
 * Transaction:     Có(mở trước handler         ko
 *                  ,lưu và commit)
 * Bắt lỗi rằng buộc:   Có                      ko
 * Cache;               ko                      có
 */

//1. COMMAND: gói dữ liệu đầu vào. ICommand (không có <T>) = lệnh GHI và KHÔNG trả dữ liệu (kết quả HTTP 204)
//   ICommand => TransactionBehavior mở transaction và tự SaveChanges khi Result thành công
//   dùng Guid (không phải Guid?) vì facilityId lấy từ URL, luôn có giá trị. Sai định dạng thì đã bị 400 ở bước binding
public sealed record RemoveFavoriteFacilityCommand(Guid FacilityId) : ICommand;

//2. VALIDATOR: chỉ ktra "hình dạng" dữ liệu, không đụng db
//   ValidationBehavior tự tìm class này (nhờ kế thừa AbstractValidator<...>) và chạy TRƯỚC handler
public sealed class RemoveFavoriteFacilityValidator : AbstractValidator<RemoveFavoriteFacilityCommand>
{
    public RemoveFavoriteFacilityValidator()
    {
        RuleFor(x => x.FacilityId)                                  //đặt luật cho thuộc tính FacilityId
            .NotEmpty()                                             //Guid.Empty (toàn số 0) là rỗng => sai
            .WithErrorCode(FavoriteErrors.FacilityIdRequired.Code); //gắn mã lỗi => client nhận 422 + errors[].code
    }
}

//3. HANDLER: nghiệp vụ. Công cụ cần dùng được tiêm qua constructor
public sealed class RemoveFavoriteFacilityHandler(
    ICurrentUser currentUser,                  //biết ai đang đăng nhập
    IFavoriteFacilityRepository favorites,     //truy cập dữ liệu (qua hợp đồng, không biết EF)
    TimeProvider timeProvider)                 //lấy giờ hiện tại. Luật cứng: không dùng DateTime.Now
    : ICommandHandler<RemoveFavoriteFacilityCommand>
{
    public async Task<Result> Handle(RemoveFavoriteFacilityCommand request, CancellationToken cancellationToken)
    {
        //Bước 1: lấy người đang đăng nhập. UserId KHÔNG nhận từ client (R2: chỉ thao tác trên danh sách của mình)
        if (currentUser.UserId is not { } userId)
            return Result.Failure(CommonErrors.Unauthorized);

        //Bước 2: xóa mềm bằng 1 câu UPDATE có điều kiện. Repository trả true nếu đúng 1 dòng được cập nhật
        var removed = await favorites.SoftDeleteAsync(userId, request.FacilityId, timeProvider.GetUtcNow(), cancellationToken);

        //Bước 3: 0 dòng = không có lượt thích nào để bỏ (chưa thích, bỏ rồi, hoặc cơ sở đã xóa) => M4 (404)
        //KHÔNG gọi SaveChanges: TransactionBehavior tự lưu và commit khi nhận Result.Success
        return removed ? Result.Success() : Result.Failure(FavoriteErrors.NotFound);
    }
}
