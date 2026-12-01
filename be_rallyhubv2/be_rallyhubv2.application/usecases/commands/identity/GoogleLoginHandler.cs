using be_rallyhubv2.application.abstractions;
using be_rallyhubv2.application.services;
using be_rallyhubv2.contract.abstractions.messages;
using be_rallyhubv2.contract.abstractions.results;
using be_rallyhubv2.contract.services.identity;
using be_rallyhubv2.domain.abstractions.repositories;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.application.usecases.commands.identity;

public sealed class GoogleLoginHandler(
    IGoogleTokenVerifier verifier,
    IUserRepository users,
    IRoleRepository roles,
    SessionIssuer sessionIssuer,
    TimeProvider timeProvider): ICommandHandler<Command.GoogleLogin, Response.Session>
{
    public async Task<Result<Response.Session>> Handle(Command.GoogleLogin request, CancellationToken cancellationToken)
    {
        var google = await verifier.VerifyAsync(request.IdToken, cancellationToken);
        if(google is null)
            return Result<Response.Session>.Failure(IdentityErrors.InvalidGoogleToken);
        
        if(!google.EmailVerified)
            return Result<Response.Session>.Failure(IdentityErrors.GoogleEmailNotVerified);

        var user = await users.GetByExternalLoginAsync(ExternalLoginProvider.Google, google.Subject, cancellationToken) 
            ?? await LinkOrRegisterAsync(google, cancellationToken);
        
        if(user.Status == UserStatus.Banned)
            return Result<Response.Session>.Failure(IdentityErrors.AccountBanned);
        
        var (session, _) = await sessionIssuer.IssueAsync(user, Guid.NewGuid(), cancellationToken);
        
        return Result<Response.Session>.Success(session);
    }

    private async Task<User> LinkOrRegisterAsync(GoogleIdentity google, CancellationToken cancellationToken)
    {
        var email = google.Email.ToLowerInvariant();
        var now = timeProvider.GetUtcNow();
        var externalLogin = new UserExternalLogin
        {
            Provider = ExternalLoginProvider.Google,
            ProviderSubject = google.Subject
        };

        var existing = await users.GetByEmailAsync(email, cancellationToken);
        if (existing is not null)
        {
            //Tài khoảng chưa xác thực có thể do người khác tạo trước bằng email đó
            //bỏ mật khẩu cũ để họ ko đăng nhập được nữa
            if (existing.Status == UserStatus.NotVerified)
            {
                existing.PasswordHash = null;
                existing.Status = UserStatus.Verified;
                existing.EmailVerifiedAt = now;
            }
            
            existing.ExternalLogins.Add(externalLogin);
            return  existing;
        }

        var customerRole = await roles.GetByKeyAsync(RoleKey.Customer, cancellationToken);
        var fullName = string.IsNullOrWhiteSpace(google.FullName) ? email : google.FullName.Trim();

        var user = new User
        {
            Email = email,
            Status = UserStatus.Verified,
            EmailVerifiedAt = now,
            Profile = new UserProfile
            {
                FullName = fullName.Length > 150 ? fullName[..150] : fullName,
                AvatarUrl = google.PictureUrl?.Length <= 2048 ? google.PictureUrl : null,
            },
            UserRoles = { new UserRole { RoleId = customerRole.Id, Role = customerRole } },
            ExternalLogins = { externalLogin }

        };
        users.Add(user);
        
        return user;
    } 
}