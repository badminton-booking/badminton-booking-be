using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.favorite;

public sealed record AddFavoriteFacilityCommand(Guid FacilityId) : ICommand;

public sealed class AddFavoriteFacilityValidator : AbstractValidator<AddFavoriteFacilityCommand>
{
    public AddFavoriteFacilityValidator()
    {
        // ValidationBehavior chạy cái này trước Handle. Guid.Empty hợp lệ về định dạng nhưng bị từ chối ở đây.
        RuleFor(x => x.FacilityId).NotEmpty().WithErrorCode(FavoriteErrors.FacilityIdRequired.Code);
    }
}

public sealed class AddFavoriteFacilityHandler(ICurrentUser currentUser, IFavoriteFacilityRepository favorites,
    TimeProvider timeProvider) : ICommandHandler<AddFavoriteFacilityCommand>
{
    public async Task<Result> Handle(AddFavoriteFacilityCommand request, CancellationToken cancellationToken)
    {
        // RequirePermission ở API đã xác nhận người dùng có UserId hợp lệ.
        var userId = currentUser.UserId!.Value;
        var facilityId = request.FacilityId;
        var status = await favorites.GetFacilityStatusAsync(facilityId, cancellationToken);
        if (status is null)
            return Result.Failure(FavoriteErrors.FacilityUnavailable);

        // kiếm lượt thích, check xem có favoriteRecord có tồn tại hay là đang thích hay ko 
        var favoriteRecord = await favorites.FindIncludingDeletedAsync(userId, facilityId, cancellationToken);
        if (favoriteRecord != null && favoriteRecord.IsDeleted == false)
        {
            return Result.Failure(FavoriteErrors.AlreadyExists);
        }

        if (status != FacilityStatus.Active)
            return Result.Failure(FavoriteErrors.FacilityUnavailable);

        if (favoriteRecord is null)
        {
            favorites.Add(new FavoriteFacility { UserId = userId, FacilityId = facilityId });
            return Result.Success();
        }

        // Đã từng thích rồi bỏ. Khóa duy nhất (UserId, FacilityId) yêu cầu dùng lại dòng cũ.
        var restored = await favorites.RestoreAsync(userId, facilityId, timeProvider.GetUtcNow(), cancellationToken);
        // Hai request có thể cùng đọc thấy IsDeleted = true và đều qua bước kiểm tra ban đầu.
        // Nếu request kia khôi phục trước, UPDATE của request này không còn dòng nào khớp
        // với IsDeleted = true. Khi đó restored = 0 nên trả 409 thay vì báo thành công.
        return restored == 1 ? Result.Success() : Result.Failure(FavoriteErrors.AlreadyExists);
    }
}
