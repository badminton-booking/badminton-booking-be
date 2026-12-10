using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.application.features.identity;

public sealed record GetMeQuery: IQuery<UserInfoResponse>;

public class GetMeHandler(ICurrentUser currentUser, IUserRepository users, IPermissionRepository permissions)
    : IQueryHandler<GetMeQuery, UserInfoResponse>
{
    public async Task<Result<UserInfoResponse>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result<UserInfoResponse>.Failure(CommonErrors.Unauthorized);
        
        var user = await users.GetDetailsAsync(userId, cancellationToken);
        if (user is null || user.Status == UserStatus.Banned)
            return Result<UserInfoResponse>.Failure(CommonErrors.Unauthorized);

        var roles = user.UserRoles.Select(x => x.Role!.RoleKey.ToString().ToUpperInvariant()).ToArray();
        var codes = await permissions.GetCodeByUserIdAsync(userId, cancellationToken);

        return Result<UserInfoResponse>.Success(UserInfoMapper.ToUserInfo(user, roles, codes));
    }
}
