using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.favorites;

//Command + Validator + Handler
//Khó hơn Remove ở chỗ: mỗi cặp khách - cơ sở chỉ được có đúng 1 dòng trong database, kể cả khi dòng đó đã xóa mềm
//=> thích lại thì phải khôi phục dòng cũ chứ k được thêm dòng mới

//facilityId lấy từ url nên k cần AddFavoriteFacilityRequest
public sealed record AddFavoriteFacilityCommand(Guid FacilityId) : ICommand;

public sealed class AddFavoriteFacilityValidator : AbstractValidator<AddFavoriteFacilityCommand>
{
    public AddFavoriteFacilityValidator()
    {
        RuleFor(x => x.FacilityId)
            .NotEmpty().WithErrorCode(FavoriteErrors.FacilityIdRequired.Code);
    }
}

public sealed class AddFavoriteFacilityHandler(
    ICurrentUser currentUser,
    IFavoriteFacilityRepository favorites,
    TimeProvider timeProvider)
    : ICommandHandler<AddFavoriteFacilityCommand>
{
    public async Task<Result> Handle(AddFavoriteFacilityCommand request, CancellationToken cancellationToken)
    {
        //Bước 1: lấy người đang đăng nhập
        if (currentUser.UserId is not { } userId)
            return Result.Failure(CommonErrors.Unauthorized);

        //Bước 2: cơ sở phải tồn tại và chưa bị xóa, null = k có => M5
        var status = await favorites.GetFacilityStatusAsync(request.FacilityId, cancellationToken);
        if (status is null)
            return Result.Failure(FavoriteErrors.FacilityUnavailable);

        //Bước 3: tìm lượt thích cũ, tính cả dòng đã bỏ thích
        var favorite = await favorites.FindIncludingDeletedAsync(userId, request.FacilityId, cancellationToken);

        //Bước 4: đang thích rồi => M3
        //phải kiểm TRƯỚC bước 5: cơ sở đã thích rồi mới tạm ngưng thì vẫn báo M3 chứ k phải M5 (TDD mục 2.3)
        if (favorite is { IsDeleted: false })
            return Result.Failure(FavoriteErrors.AlreadyExists);

        //Bước 5: chỉ thích được cơ sở đang hoạt động (R4) => M5
        if (status != FacilityStatus.Active)
            return Result.Failure(FavoriteErrors.FacilityUnavailable);

        //Bước 6a: chưa từng thích => thêm dòng mới
        //Add chỉ mới đánh dấu thôi, TransactionBehavior gọi SaveChanges thì mới INSERT thật
        //2 request cùng thêm 1 lúc thì unique index chặn 1 thằng, ConstraintErrorMap dịch lỗi đó thành M3
        if (favorite is null)
        {
            favorites.Add(new FavoriteFacility { UserId = userId, FacilityId = request.FacilityId });
            return Result.Success();
        }

        //Bước 6b: từng thích rồi bỏ => khôi phục dòng cũ. false = request khác vừa khôi phục trước mình => M3
        var restored = await favorites.RestoreAsync(userId, request.FacilityId, timeProvider.GetUtcNow(), cancellationToken);
        return restored ? Result.Success() : Result.Failure(FavoriteErrors.AlreadyExists);
    }
}
