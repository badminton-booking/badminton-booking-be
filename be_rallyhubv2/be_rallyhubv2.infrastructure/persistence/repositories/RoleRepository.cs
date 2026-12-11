using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

public sealed class RoleRepository(AppDbContext dbContext) : RepositoryBase<Role>(dbContext), IRoleRepository
{
    public Task<Role> GetByKeyAsync(RoleKey roleKey, CancellationToken cancellationToken)
        => Set.SingleAsync(x => x.RoleKey == roleKey, cancellationToken);
}