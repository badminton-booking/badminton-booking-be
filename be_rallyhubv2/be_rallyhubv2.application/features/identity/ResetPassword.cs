using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.identity;

public sealed record ResetPasswordCommand(string Email, string Code, string NewPassword) : ICommand, ISensitiveRequest;

public sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrors.EmailRequired.Code)
            .EmailAddress().WithErrorCode(IdentityErrors.EmailInvalid.Code)
            .Must(email => email.Trim().Length <= 320).WithErrorCode(IdentityErrors.EmailInvalid.Code);

        RuleFor(x => x.Code)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrors.VerificationCodeInvalid.Code)
            .Matches("^[0-9]{6}$").WithErrorCode(IdentityErrors.VerificationCodeInvalid.Code);

        RuleFor(x => x.NewPassword)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrors.PasswordWeak.Code)
            .Length(8, 128).WithErrorCode(IdentityErrors.PasswordWeak.Code)
            .Matches("[A-Za-z]").WithErrorCode(IdentityErrors.PasswordWeak.Code)
            .Matches("[0-9]").WithErrorCode(IdentityErrors.PasswordWeak.Code);
    }
}

public sealed class ResetPasswordHandler(
    IVerificationCodeStore store,
    IUserRepository users,
    ITokenService tokenService,
    IPasswordHasher passwordHasher,
    IRefreshTokenRepository refreshTokens,
    TimeProvider timeProvider)
    : ICommandHandler<ResetPasswordCommand>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        // store.EnsureAvailableAsync. Redis lỗi → 500.
        await store.EnsureAvailableAsync(cancellationToken);
        //     Chuẩn hóa email, users.GetByEmailAsync.
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(email, cancellationToken);

        if (user is null)
            return Result.Failure(IdentityErrors.ResetCodeInvalid);
        
        await users.LockAndReloadAsync(user, cancellationToken);
        
        if (user.Status == UserStatus.Banned)
            return Result.Failure(IdentityErrors.AccountBanned);

        var codeHash = tokenService.HashToken($"{email}:{request.Code}");
        var outcome = await store.AttemptResetAsync(email, codeHash, cancellationToken);

        if (outcome == CodeAttemptOutcome.Wrong)
            return Result.Failure(IdentityErrors.ResetCodeInvalid);

        if (outcome != CodeAttemptOutcome.Verified)
            return Result.Failure(IdentityErrors.ResetCodeExpired);

        var now = timeProvider.GetUtcNow();
        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        if (user.Status == UserStatus.NotVerified)
        {
            user.Status = UserStatus.Verified;
            user.EmailVerifiedAt = now;
        }

        await refreshTokens.RevokeAllAsync(user.Id, null, now, cancellationToken);
        return Result.Success();
    }
}


