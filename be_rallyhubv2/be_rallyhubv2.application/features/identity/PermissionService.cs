using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.application.features.identity;

public interface IPermissionService
{
    Task<IReadOnlyList<string>> GetPermissionsAsync(Guid userId, CancellationToken cancellationToken);//lấy danh sách permission của user
    Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken);//ktra user có quyền permiss cụ thể hay k
}

public sealed class PermissionService(IPermissionRepository repository, ICacheService cache) : IPermissionService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);

    public async Task<IReadOnlyList<string>> GetPermissionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var key = $"permissions:{userId}";

        var cached = await cache.GetAsync<string[]>(key, cancellationToken);
        if (cached is not null)
            return cached;

        var codes = (await repository.GetCodeByUserIdAsync(userId, cancellationToken));
        await cache.SetAsync(key, codes, CacheDuration, cancellationToken);

        return codes;

    }

    public async Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken)
        => (await GetPermissionsAsync(userId, cancellationToken)).Contains(permissionCode);
}
