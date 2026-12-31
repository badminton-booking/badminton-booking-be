using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.domain.entities;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

public sealed class RefreshTokenRepository(AppDbContext dbContext) : RepositoryBase<RefreshToken>(dbContext), IRefreshTokenRepository
{

    public async Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken)
        => await Set.FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

    public async Task<bool> TryRevokeAsync(Guid tokenId, DateTimeOffset now, CancellationToken cancellationToken)
        => await Set
            .Where(x => x.Id == tokenId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.UpdatedAt, now), cancellationToken) == 1;


    public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
        => Set
            .Where(x => x.FamilyId == familyId && x.RevokedAt == null)
            .ExecuteUpdateAsync(x => x
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.UpdatedAt, now), cancellationToken);

    public Task RevokeAllAsync(Guid userId, Guid? exceptFamilyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        //Tìm các thiết bị đã được đăng nhập và còn phiên
        var tokens = Set.Where(x => x.UserId == userId && x.RevokedAt == null);

        // Chừa lại phiên cần giữ, nếu có
        if (exceptFamilyId is not null)
            tokens = tokens.Where(x => x.FamilyId != exceptFamilyId);

        return tokens.ExecuteUpdateAsync(x => x
            .SetProperty(x => x.RevokedAt, now)
            .SetProperty(x => x.UpdatedAt, now), cancellationToken);
    }
}
