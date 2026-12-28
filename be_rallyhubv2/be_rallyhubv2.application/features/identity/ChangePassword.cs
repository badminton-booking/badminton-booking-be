using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;

// using be_rallyhubv2.application.features.identity;
using FluentValidation;

namespace be_rallyhubv2.application.features.identity;

public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword, string? RefreshToken)
    : ICommand, ISensitiveRequest;

//ICommand chỗ này được hiểu là:
// 1 - Handler trả về Result, vì nó có kế thừa IRequest<Result>
// 2 - Request này ghi dữ liêu -> có mở transaction
// => trả ra 204

//ISensitiveRequest là 1 cái nhãn để cái loggingbehavior k lưu nội dung vào log thôi.

//Validator
public sealed class ChangePasswordValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordValidator()
    {
        //
        RuleFor(x => x.CurrentPassword)
        .Cascade(CascadeMode.Stop) //sai điều kiện đầu thì dừng, để mỗi filed chỉ báo 1 lỗi
        .NotEmpty().WithErrorCode(IdentityErrors.PasswordRequired.Code)
        .MaximumLength(128).WithErrorCode(IdentityErrors.CurrentPasswordWrong.Code);

        RuleFor(x => x.NewPassword)
        .Cascade(CascadeMode.Stop)
        .NotEmpty().WithErrorCode(IdentityErrors.PasswordWeak.Code)
        .Length(8, 128).WithErrorCode(IdentityErrors.PasswordWeak.Code)
        .Matches("[A-Za-z]").WithErrorCode(IdentityErrors.PasswordWeak.Code)
        .Matches("[0-9]").WithErrorCode(IdentityErrors.PasswordWeak.Code);
    }
    //ValidationBehavior -> tự tìm và chạy ChangePasswordValidator
    //Mở transaction
}

//handler làm 3 việc:
// + Xác nhận tài khoản
// + Đổi mật khẩu
// + Sau khi đổi thì logout khỏi các thiết bị khác
public sealed class ChangePasswordHandler(
    ICurrentUser currentUser,
    IUserRepository users,
    IPasswordHasher hasher,
    ITokenService tokenService,
    IRefreshTokenRepository refreshTokens,
    TimeProvider timeProvider) : ICommandHandler<ChangePasswordCommand>
{
    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure(CommonErrors.Unauthorized);

        // 2. Khóa, rồi đọc user. Không có → Unauthorized
        await users.LockAsync(userId, cancellationToken);
        var user = await users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return Result.Failure(CommonErrors.Unauthorized);

        if (user.Status == UserStatus.Banned)
            return Result.Failure(IdentityErrors.AccountBanned);

        if (user.PasswordHash is null)
            return Result.Failure(IdentityErrors.PasswordNotSet);

        if (!hasher.Verify(request.CurrentPassword, user.PasswordHash))
            return Result.Failure(IdentityErrors.CurrentPasswordWrong);

        if (request.CurrentPassword == request.NewPassword)
            return Result.Failure(IdentityErrors.PasswordUnchanged);

        user.PasswordHash = hasher.Hash(request.NewPassword);

        Guid? keepFamilyId = null;
        if (!string.IsNullOrEmpty(request.RefreshToken))
        {
            var token = await refreshTokens.GetByHashAsync(tokenService.HashToken(request.RefreshToken), cancellationToken);
            if (token?.UserId == userId)
                keepFamilyId = token.FamilyId;// xác định thiết bị đang thực hiện việc request để giữ lại phiên
        }

        await refreshTokens.RevokeAllAsync(userId, keepFamilyId, timeProvider.GetUtcNow(), cancellationToken);

        return Result.Success();
    }
}

