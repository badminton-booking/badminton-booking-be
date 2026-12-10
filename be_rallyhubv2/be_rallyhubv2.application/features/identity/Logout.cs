using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.application.features.identity;

public sealed record LogoutCommand(string? RefreshToken): ICommand, ISensitiveRequest;

public sealed class LogoutHandler(IRefreshTokenRepository refreshTokens, ITokenService tokenService, TimeProvider timeProvider): ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
            return Result.Success();
        
        var token = await refreshTokens.GetByHashAsync(tokenService.HashToken(request.RefreshToken), cancellationToken);
        
        if(token is not null)
            await refreshTokens.RevokeFamilyAsync(token.FamilyId, timeProvider.GetUtcNow(), cancellationToken);
        
        return Result.Success();
      
    }
}
