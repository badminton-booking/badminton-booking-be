using be_rallyhubv2.application.abstractions;
using be_rallyhubv2.application.services;
using be_rallyhubv2.contract.abstractions.messages;
using be_rallyhubv2.contract.abstractions.results;
using be_rallyhubv2.contract.services.identity;
using be_rallyhubv2.domain.abstractions.repositories;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.application.usecases.commands.identity;

public sealed class RefreshSessionHandler(IRefreshTokenRepository repositoryToken, IUserRepository users, 
    ITokenService tokenService,
    SessionIssuer sessionIssuer,
    TimeProvider timeProvider) : ICommandHandler<Command.RefreshSession, Response.RefreshOutcome>
{
    public async Task<Result<Response.RefreshOutcome>> Handle(Command.RefreshSession request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var current =
            await repositoryToken.GetByHashAsync(tokenService.HashToken(request.RefreshToken), cancellationToken);

        if (current is null || current.ExpiresAt <= now)
            return Result<Response.RefreshOutcome>.Failure(IdentityErrors.InvalidRefreshToken);
        //Token đã dùng rồi mà lại xuất hiện: có thể bị đánh cắp. Thu hồi cả chuỗi luôn
        if(current.RevokedAt is not null)
            return await RevokeFamilyAsync(current.FamilyId,  now, cancellationToken);
        
        var user = await users.GetByIdAsync(current.UserId, cancellationToken);
        if (user is null || user.Status != UserStatus.Verified)
            return await RevokeFamilyAsync(current.FamilyId, now, cancellationToken);
        //có khả năng 2 request cùng lúc dùng 1 token
        if(!await repositoryToken.TryRevokeAsync(current.Id, now, cancellationToken))
            return Result<Response.RefreshOutcome>.Failure(IdentityErrors.InvalidRefreshToken);
        
        var (session, replacement) = await sessionIssuer.IssueAsync(user, current.FamilyId, cancellationToken);

        current.RevokedAt = now;
        current.ReplacedByTokenId = replacement.Id;
        
        return Result<Response.RefreshOutcome>.Success(new Response.RefreshOutcome(session));

    }
    //roke của họ ko được văng lỗi, vì transaction sẽ rollback
    private async Task<Result<Response.RefreshOutcome>> RevokeFamilyAsync(Guid familyId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await repositoryToken.RevokeFamilyAsync(familyId, now, cancellationToken);

        return Result<Response.RefreshOutcome>.Success(new Response.RefreshOutcome(null));
    }
}