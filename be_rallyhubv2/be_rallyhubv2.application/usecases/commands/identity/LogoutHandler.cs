using be_rallyhubv2.application.abstractions;
using be_rallyhubv2.contract.abstractions.messages;
using be_rallyhubv2.contract.abstractions.results;
using be_rallyhubv2.contract.services.identity;
using be_rallyhubv2.domain.abstractions.repositories;

namespace be_rallyhubv2.application.usecases.commands.identity;

public sealed class LogoutHandler(IRefreshTokenRepository refreshTokens, ITokenService tokenService, TimeProvider timeProvider): ICommandHandler<Command.Logout>
{
    public async Task<Result> Handle(Command.Logout request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
            return Result.Success();
        
        var token = await refreshTokens.GetByHashAsync(tokenService.HashToken(request.RefreshToken), cancellationToken);
        
        if(token is not null)
            await refreshTokens.RevokeFamilyAsync(token.FamilyId, timeProvider.GetUtcNow(), cancellationToken);
        
        return Result.Success();
      
    }
}