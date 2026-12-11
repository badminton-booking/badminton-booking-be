using be_rallyhubv2.domain.entities;

namespace be_rallyhubv2.domain.repositories;

public interface IConfigRepository: IRepositoryBase<Config>
{
    Task<(IReadOnlyList<Config> Items, int TotalCount)> GetPlatformPageAsync(string? keyContains, int skip, int take, CancellationToken cancellationToken);
    
    Task<Config?> GetPlatformByKeyAsync(string key, CancellationToken cancellationToken);
}