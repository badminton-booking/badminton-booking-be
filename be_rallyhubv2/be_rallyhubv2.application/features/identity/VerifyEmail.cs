using System.ComponentModel;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.identity;

public sealed record VerifyEmailCommand(string Email, string Password, string Code) : ICommand<SessionResponse>, ISensitiveRequest;

public sealed class VerifyEmailValidator : AbstractValidator<VerifyEmailCommand>
{
    public VerifyEmailValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(IdentityErrors.EmailRequired.Code)
            .EmailAddress()
            .WithErrorCode(IdentityErrors.EmailInvalid.Code)
            .Must(x => x.Trim().Length <= 320)
            .WithErrorCode(IdentityErrors.EmailInvalid.Code);

        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(IdentityErrors.PasswordRequired.Code);

        RuleFor(x => x.Code)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(IdentityErrors.VerificationCodeInvalid.Code)
            .Matches("^[0-9]{6}$")
            .WithErrorCode(IdentityErrors.VerificationCodeInvalid.Code);
    }
}

public sealed class VerifyEmailHandler(IUserRepository users, IVerificationCodeStore verificationCodeStore,
    IPasswordHasher passwordHasher, ITokenService tokenService, SessionIssuer sessionIssuer, TimeProvider timeProvider)
    : ICommandHandler<VerifyEmailCommand, SessionResponse>
{
    public async Task<Result<SessionResponse>> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {

        await verificationCodeStore.EnsureAvailableAsync(cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(email, cancellationToken);

        if (user is null)
        {
            passwordHasher.Hash(request.Password);//time tracking
            return Result<SessionResponse>.Failure(IdentityErrors.VerificationFailed);
        }


        if (user.Status == UserStatus.Banned)
        {
            return Result<SessionResponse>.Failure(IdentityErrors.RegistrationBanned);
        }

        if (user.Status == UserStatus.Verified)
        {
            return Result<SessionResponse>.Failure(IdentityErrors.EmailAlreadyVerified);
        }

        var passwordOk = user.PasswordHash is not null &&
                         passwordHasher.Verify(request.Password, user.PasswordHash);

        var codeHash = tokenService.HashToken($"{email}:{request.Code}");

        var outcome = await verificationCodeStore.AttemptAsync(email, codeHash, passwordOk, cancellationToken);

        var error = outcome switch
        {
            CodeAttemptOutcome.Verified => null,
            CodeAttemptOutcome.Expired => IdentityErrors.VerificationCodeExpired,
            CodeAttemptOutcome.NoCode when passwordOk => IdentityErrors.VerificationCodeExpired,
            CodeAttemptOutcome.AlreadyUsed => IdentityErrors.EmailAlreadyVerified,
            _ => IdentityErrors.VerificationFailed
        };

        if (error is not null)
            return Result<SessionResponse>.Failure(error);


        user.Status = UserStatus.Verified;
        user.EmailVerifiedAt = timeProvider.GetUtcNow();

        var (session, _) = await sessionIssuer.IssueAsync(user, Guid.NewGuid(), cancellationToken);
        return Result<SessionResponse>.Success(session);

    }
}

