using System.Security.Cryptography;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.identity;

public sealed record ResendVerificationCommand(string Email): ICommand, ISensitiveRequest;

public sealed class ResendVerificationValidator : AbstractValidator<ResendVerificationCommand>
{
    public ResendVerificationValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(IdentityErrors.EmailRequired.Code)
            .EmailAddress().WithErrorCode(IdentityErrors.EmailInvalid.Code)
            .Must(x =>  x.Trim().Length <= 320).WithErrorCode(IdentityErrors.EmailInvalid.Code);
    }
} 

public sealed class ResendVerificationCommandHandler(IVerificationCodeStore verificationCodeStore, 
    IUserRepository users, VerificationCodeSender verificationCodeSender
    ) : ICommandHandler<ResendVerificationCommand>
{
    public async Task<Result> Handle(ResendVerificationCommand request, CancellationToken cancellationToken)
    {
        
        await verificationCodeStore.EnsureAvailableAsync(cancellationToken);
        
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(email, cancellationToken);

        if (user is null)
            return Result.Failure(IdentityErrors.EmailNotRegistered);
        
        if(user.Status == UserStatus.Banned)
            return Result.Failure(IdentityErrors.RegistrationBanned);
        
        if (user.Status == UserStatus.Verified)
            return Result.Failure(IdentityErrors.EmailAlreadyVerified);
        
        var outcome = await verificationCodeSender.ResendAsync(email, cancellationToken);

        return outcome == IssueOutcome.Issued
            ? Result.Success()
            : Result.Failure(IdentityErrors.CodeRequestTooMany);
                        
    }
} 