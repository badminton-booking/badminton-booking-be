using be_rallyhubv2.application.abstractions;
using be_rallyhubv2.application.services;
using be_rallyhubv2.contract.abstractions.messages;
using be_rallyhubv2.contract.abstractions.results;
using be_rallyhubv2.contract.services.identity;
using be_rallyhubv2.domain.abstractions.repositories;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.application.usecases.commands.identity;

public class LoginHandler(IUserRepository users, IPasswordHasher passwordHasher, SessionIssuer sessionIssuer): ICommandHandler<Command.Login, Response.Session>
{
    public async Task<Result<Response.Session>> Handle(Command.Login request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(email, cancellationToken);
        //login bằng google thì password null
        //trường hợp có dùng gmail đã đăng kí goole để đăng nhập
            //không tồn tại user
        if (user?.PasswordHash is null)
        {
            passwordHasher.Hash(request.Password);
            return Result<Response.Session>.Failure(IdentityErrors.InvalidCredentials);
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
            return Result<Response.Session>.Failure(IdentityErrors.InvalidCredentials);
        
        if (user.Status == UserStatus.Banned)
            return Result<Response.Session>.Failure(IdentityErrors.AccountBanned);
        if (user.Status == UserStatus.NotVerified)
            return Result<Response.Session>.Failure(IdentityErrors.EmailNotVerified);
        
        var (session, _) = await sessionIssuer.IssueAsync(user, Guid.NewGuid(), cancellationToken);
        
        return Result<Response.Session>.Success(session);
            
    }
}