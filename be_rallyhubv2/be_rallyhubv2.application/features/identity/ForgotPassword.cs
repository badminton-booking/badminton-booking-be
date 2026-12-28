using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorites;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;
using FluentValidation.Validators;

namespace be_rallyhubv2.application.features.identity;

public sealed record ForgotPasswordCommand(String Email) : ICommand, ISensitiveRequest;

public sealed class ForgotPasswordValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrors.EmailRequired.Code)
            .Must(email => email.Trim().Length <= 320).WithErrorCode(IdentityErrors.EmailInvalid.Code)
            .EmailAddress().WithErrorCode(IdentityErrors.EmailInvalid.Code);
    }
    
}

public sealed class ForgotPasswordHandler(
    IVerificationCodeStore store,
    IUserRepository users,
    VerificationCodeSender codeSender) : ICommandHandler<ForgotPasswordCommand>
{
    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        // store.EnsureAvailableAsync. Redis lỗi → 500.
        await store.EnsureAvailableAsync(cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(email, cancellationToken);

        if (user is null)
            return Result.Failure(IdentityErrors.EmailNotRegistered);
        //     Banned → Identity.AccountBanned.
        if (user.Status == UserStatus.Banned)
            return Result.Failure(IdentityErrors.AccountBanned);

        var outcome = await codeSender.SendResetCodeAsync(email, cancellationToken);
        return outcome == IssueOutcome.Issued
            ? Result.Success()
            : Result.Failure(IdentityErrors.CodeRequestTooMany);
    }
}
