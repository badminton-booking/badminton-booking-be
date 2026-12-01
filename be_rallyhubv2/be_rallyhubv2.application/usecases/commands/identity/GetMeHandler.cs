using be_rallyhubv2.application.abstractions;
using be_rallyhubv2.application.services;
using be_rallyhubv2.contract.abstractions.common;
using be_rallyhubv2.contract.abstractions.messages;
using be_rallyhubv2.contract.abstractions.results;
using be_rallyhubv2.contract.services.identity;
using be_rallyhubv2.domain.abstractions.repositories;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.application.usecases.commands.identity;

public class GetMeHandler(ICurrentUser currentUser, IUserRepository users, IPermissionRepository permissions)
    : IQueryHandler<Query.GetMe, Response.UserInfo>
{
    public async Task<Result<Response.UserInfo>> Handle(Query.GetMe request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result<Response.UserInfo>.Failure(CommonErrors.Unauthorized);
        
        var user = await users.GetDetailsAsync(userId, cancellationToken);
        if (user is null || user.Status == UserStatus.Banned)
            return Result<Response.UserInfo>.Failure(CommonErrors.Unauthorized);

        var roles = user.UserRoles.Select(x => x.Role!.RoleKey.ToString().ToUpperInvariant()).ToArray();
        var codes = await permissions.GetCodeByUserIdAsync(userId, cancellationToken);

        return Result<Response.UserInfo>.Success(UserInfoMapper.ToUserInfo(user, roles, codes));
        throw new NotImplementedException();
    }
}