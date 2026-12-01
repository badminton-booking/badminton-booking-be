using be_rallyhubv2.domain.entities;

namespace be_rallyhubv2.domain.abstractions.repositories;

public interface IRefreshTokenRepository: IRepositoryBase<RefreshToken>
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken);
    
    Task<bool> TryRevokeAsync(Guid tokenId, DateTimeOffset now, CancellationToken cancellationToken);
    
    Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken);
}