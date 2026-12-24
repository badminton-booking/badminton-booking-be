using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.favorites;

//Command + Validator + Handler
//Đi theo UpdatePlatformConfig vì cùng là thay đổi dữ liệu

//ICommand (k có <T>) => ghi dữ liệu và k trả gì ra => thành công là 204
public sealed record RemoveFavoriteFacilityCommand(Guid FacilityId) : ICommand;

//Validator chỉ ktra hình dạng dữ liệu, k đụng tới database. ValidationBehavior tự chạy nó TRƯỚC handler
//"abc" thì đã bị chặn 400 từ lúc binding ở endpoint rồi, còn ở đây chặn Guid toàn số 0 => 422
public sealed class RemoveFavoriteFacilityValidator : AbstractValidator<RemoveFavoriteFacilityCommand>
{
    public RemoveFavoriteFacilityValidator()
    {
        RuleFor(x => x.FacilityId)
            .NotEmpty().WithErrorCode(FavoriteErrors.FacilityIdRequired.Code);
    }
}

public sealed class RemoveFavoriteFacilityHandler(
    ICurrentUser currentUser,
    IFavoriteFacilityRepository favorites,
    TimeProvider timeProvider)  //lấy giờ hiện tại, k dùng DateTime.Now để sau này viết test còn giả được giờ
    : ICommandHandler<RemoveFavoriteFacilityCommand>
{
    public async Task<Result> Handle(RemoveFavoriteFacilityCommand request, CancellationToken cancellationToken)
    {
        //Bước 1: lấy người đang đăng nhập, giống bên List
        if (currentUser.UserId is not { } userId)
            return Result.Failure(CommonErrors.Unauthorized);

        //Bước 2: xóa mềm, true = có đúng 1 dòng được cập nhật
        var removed = await favorites.SoftDeleteAsync(userId, request.FacilityId, timeProvider.GetUtcNow(), cancellationToken);

        //Bước 3: k có dòng nào => chưa thích, đã bỏ rồi, hoặc cơ sở đã bị xóa => M4 (404)
        //k gọi SaveChanges ở đây, TransactionBehavior tự lo commit khi Success và rollback khi Failure
        return removed ? Result.Success() : Result.Failure(FavoriteErrors.NotFound);
    }
}
