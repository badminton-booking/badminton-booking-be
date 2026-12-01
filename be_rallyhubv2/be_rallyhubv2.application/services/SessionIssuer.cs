using be_rallyhubv2.application.abstractions;
using be_rallyhubv2.contract.services.identity;
using be_rallyhubv2.domain.abstractions.repositories;
using be_rallyhubv2.domain.entities;

namespace be_rallyhubv2.application.services;
//cấp một phên đăng nhập: access token + refresh token mới
public sealed class SessionIssuer(ITokenService tokenService, IRefreshTokenRepository refreshTokens, IPermissionRepository permissions, TimeProvider timeProvider)
{
    public async Task<(Response.Session Session, RefreshToken Token)> IssueAsync(
        User user, Guid familyId, CancellationToken cancellationToken)
    {
        var roles = user.UserRoles.Select(x => x.Role!.RoleKey.ToString().ToUpperInvariant()).ToArray();
        var roleIds = user.UserRoles.Select(x => x.Role!.Id).ToArray();

        var refreshValue = tokenService.CreateRefreshToken();
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenService.HashToken(refreshValue),
            FamilyId = familyId,
            ExpiresAt = timeProvider.GetUtcNow().Add(tokenService.RefreshTokenLifetime)
        };
        refreshTokens.Add(refreshToken);

        var userInfo = UserInfoMapper.ToUserInfo(user,
            roles,await permissions.GetCodeByRoleIdAsync(roleIds, cancellationToken));

        var session = new Response.Session(userInfo, new Response.Tokens(
            tokenService.CreateAccessToken(user.Id, roles),
            tokenService.AccessTokenLifetime,
            refreshValue,
            tokenService.RefreshTokenLifetime));
        
        return (session, refreshToken);

    }
}