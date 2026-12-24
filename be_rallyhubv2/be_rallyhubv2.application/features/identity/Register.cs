using System.Security.Cryptography;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;
namespace be_rallyhubv2.application.features.identity;

public sealed record RegisterCommand(string Email, string Password, string FullName) : ICommand, ISensitiveRequest;

public sealed class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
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
            .WithErrorCode(IdentityErrors.PasswordRequired.Code)
            .Length(8, 128)
            .WithErrorCode(IdentityErrors.PasswordWeak.Code)
            .Matches("[A-Za-z]")
            .WithErrorCode(IdentityErrors.PasswordWeak.Code)
            .Matches("[0-9]")
            .WithErrorCode(IdentityErrors.PasswordWeak.Code);

        RuleFor(x => x.FullName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(IdentityErrors.FullNameInvalid.Code)
            .Must(x => x.Trim().Length <= 150)
            .WithErrorCode(IdentityErrors.FullNameInvalid.Code);
    }
}

public sealed class RegisterHandler(IUserRepository users, IPasswordHasher passwordHasher, VerificationCodeSender verificationCodeSender,
    IVerificationCodeStore verificationCodeStore, IRoleRepository roleRepository) : ICommandHandler<RegisterCommand>
{

    public async Task<Result> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {

        await verificationCodeStore.EnsureAvailableAsync(cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        var existingUser = await users.GetByEmailAsync(email, cancellationToken);

        if (existingUser is not null)
        {
            return Result.Failure(existingUser.Status == UserStatus.Banned ?
                IdentityErrors.RegistrationBanned : IdentityErrors.EmailTaken);
        }

        var passwordHash = passwordHasher.Hash(request.Password);

        var customerRole = await roleRepository.GetByKeyAsync(RoleKey.Customer, cancellationToken);

        var newUser = new User
        {
            Email = email,
            PasswordHash = passwordHash,
            Status = UserStatus.NotVerified,
            Profile = new UserProfile
            {
                FullName = request.FullName.Trim()
            },
            UserRoles =
           {
               new UserRole
               {
                   RoleId = customerRole.Id,
                   Role = customerRole
               }
           }
        };
        users.Add(newUser);

        verificationCodeSender.SendAfterCommit(email);

        return Result.Success();
    }
}
