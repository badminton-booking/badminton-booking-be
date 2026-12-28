using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.application.features.identity;

public sealed record RefreshSessionCommand(string RefreshToken) : ICommand<RefreshOutcomeResponse>, ISensitiveRequest;

public sealed class RefreshSessionHandler(IRefreshTokenRepository repositoryToken, IUserRepository users,
    ITokenService tokenService,
    SessionIssuer sessionIssuer,
    TimeProvider timeProvider) : ICommandHandler<RefreshSessionCommand, RefreshOutcomeResponse>
{
    public async Task<Result<RefreshOutcomeResponse>> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var current =
            await repositoryToken.GetByHashAsync(tokenService.HashToken(request.RefreshToken), cancellationToken);

        if (current is null || current.ExpiresAt <= now)
            return Result<RefreshOutcomeResponse>.Failure(IdentityErrors.InvalidRefreshToken);
        //Token đã dùng rồi mà lại xuất hiện: có thể bị đánh cắp. Thu hồi cả chuỗi luôn
        if (current.RevokedAt is not null)
            return await RevokeFamilyAsync(current.FamilyId, now, cancellationToken);
        await users.LockAsync(current.UserId, cancellationToken);// chống khi thiết bị A refresh đúng lúc thiêt bị B đổi mật khẩu nên k bị đăng xuất
        var user = await users.GetByIdAsync(current.UserId, cancellationToken);
        if (user is null || user.Status != UserStatus.Verified)
            return await RevokeFamilyAsync(current.FamilyId, now, cancellationToken);
        //có khả năng 2 request cùng lúc dùng 1 token
        if (!await repositoryToken.TryRevokeAsync(current.Id, now, cancellationToken))
            return Result<RefreshOutcomeResponse>.Failure(IdentityErrors.InvalidRefreshToken);

        var (session, replacement) = await sessionIssuer.IssueAsync(user, current.FamilyId, cancellationToken);

        current.RevokedAt = now;
        current.ReplacedByTokenId = replacement.Id;

        return Result<RefreshOutcomeResponse>.Success(new RefreshOutcomeResponse(session));

    }
    //roke của họ ko được văng lỗi, vì transaction sẽ rollback
    private async Task<Result<RefreshOutcomeResponse>> RevokeFamilyAsync(Guid familyId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await repositoryToken.RevokeFamilyAsync(familyId, now, cancellationToken);

        return Result<RefreshOutcomeResponse>.Success(new RefreshOutcomeResponse(null));
    }
}
