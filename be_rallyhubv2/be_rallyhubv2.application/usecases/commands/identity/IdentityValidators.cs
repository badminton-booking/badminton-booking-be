using be_rallyhubv2.contract.services.identity;
using FluentValidation;

namespace be_rallyhubv2.application.usecases.commands.identity;

public sealed class LoginValidator : AbstractValidator<Command.Login>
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

public sealed class GoogleLoginValidator : AbstractValidator<Command.GoogleLogin>
{
    public GoogleLoginValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty().WithErrorCode(IdentityErrors.IdTokenRequired.Code);
    }
}