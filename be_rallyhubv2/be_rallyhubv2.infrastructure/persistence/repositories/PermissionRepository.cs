using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

public sealed class PermissionRepository(AppDbContext db): IPermissionRepository
{
    public async Task<IReadOnlyList<string>> GetCodeByUserIdAsync(Guid userId, CancellationToken cancellationToken)
        => await db.UserRoles
            .AsNoTracking()
            .Where(userRole => userRole.UserId == userId && userRole.User!.Status != UserStatus.Banned)
            .SelectMany(x => x.Role!.RolePermissions)
            .Select(x => x.Permission!.Code)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetCodeByRoleIdAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken cancellationToken)
    => await db.Set<RolePermission>()
        .AsNoTracking()
        .Where(x => roleIds.Contains(x.RoleId))
        .Select(x => x.Permission!.Code)
        .Distinct()
        .OrderBy(x => x)
        .ToListAsync(cancellationToken);
        
}
