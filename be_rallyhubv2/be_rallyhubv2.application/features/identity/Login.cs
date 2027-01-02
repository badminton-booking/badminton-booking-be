using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.identity;

public sealed record LoginCommand(string Email, string Password) : ICommand<SessionResponse>, ISensitiveRequest;

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithErrorCode(IdentityErrors.EmailRequired.Code)
            .EmailAddress().WithErrorCode(IdentityErrors.EmailInvalid.Code)
            .MaximumLength(320).WithErrorCode(IdentityErrors.EmailInvalid.Code);

        RuleFor(x => x.Password)
            .NotEmpty().WithErrorCode(IdentityErrors.PasswordRequired.Code)
            .MaximumLength(128).WithErrorCode(IdentityErrors.PasswordRequired.Code);
    }
}

public class LoginHandler(IUserRepository users, IPasswordHasher passwordHasher, SessionIssuer sessionIssuer) : ICommandHandler<LoginCommand, SessionResponse>
{
    public async Task<Result<SessionResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(email, cancellationToken);
        //login bằng google thì password null
        //trường hợp có dùng gmail đã đăng kí goole để đăng nhập
        //không tồn tại user
        if (user?.PasswordHash is null)
        {
            passwordHasher.Hash(request.Password);
            return Result<SessionResponse>.Failure(IdentityErrors.InvalidCredentials);
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
            return Result<SessionResponse>.Failure(IdentityErrors.InvalidCredentials);

        // Mật khẩu có thể bị đổi ngay sau khi so: khóa, tải lại rồi so hash
        var verifiedHash = user.PasswordHash;
        await users.LockAndReloadAsync(user, cancellationToken);
        if (user.PasswordHash != verifiedHash)
            return Result<SessionResponse>.Failure(IdentityErrors.InvalidCredentials);

        if (user.Status == UserStatus.Banned)
            return Result<SessionResponse>.Failure(IdentityErrors.AccountBanned);
        if (user.Status == UserStatus.NotVerified)
            return Result<SessionResponse>.Failure(IdentityErrors.EmailNotVerified);

        var (session, _) = await sessionIssuer.IssueAsync(user, Guid.NewGuid(), cancellationToken);

        return Result<SessionResponse>.Success(session);

    }
}
