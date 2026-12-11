using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Math.EC;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

public sealed class ConfigRepository(AppDbContext dbContext): RepositoryBase<Config>(dbContext), IConfigRepository
{
    public async Task<(IReadOnlyList<Config> Items, int TotalCount)> GetPlatformPageAsync(string? keyContains, int skip, int take, CancellationToken cancellationToken)
    {
        var query = Set.AsNoTracking().Where(x => x.Scope == ConfigScope.Platform);

        if (keyContains != null)
        {
            query = query.Where(x => x.Key.Contains(keyContains));
        }
        
        var totalCount = await query.CountAsync(cancellationToken);
        
        var items = await query.Skip(skip).Take(take).ToListAsync(cancellationToken);
        
        return (items, totalCount);
    }

    public Task<Config?> GetPlatformByKeyAsync(string key, CancellationToken cancellationToken)
        => Set.FirstOrDefaultAsync(x => x.Scope == ConfigScope.Platform && x.Key == key, cancellationToken);
    
    
}