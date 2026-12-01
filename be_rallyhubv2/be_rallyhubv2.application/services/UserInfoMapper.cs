using be_rallyhubv2.contract.services.identity;
using be_rallyhubv2.domain.entities;

namespace be_rallyhubv2.application.services;

public static class UserInfoMapper
{
    public static Response.UserInfo ToUserInfo(User user, IReadOnlyList<string> roles, IReadOnlyList<string> permission)
        => new(
            user.Id,
            user.Email,
            user.Profile?.FullName ?? user.Email,
            user.Profile?.AvatarUrl,
            roles,
            permission);
}