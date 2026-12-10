using be_rallyhubv2.domain.entities;

namespace be_rallyhubv2.application.features.identity;

public static class UserInfoMapper
{
    public static UserInfoResponse ToUserInfo(User user, IReadOnlyList<string> roles, IReadOnlyList<string> permission)
        => new(
            user.Id,
            user.Email,
            user.Profile?.FullName ?? user.Email,
            user.Profile?.AvatarUrl,
            roles,
            permission);
}