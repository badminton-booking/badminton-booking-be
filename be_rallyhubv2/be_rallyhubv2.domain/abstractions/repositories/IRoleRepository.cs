using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.domain.abstractions.repositories;

public interface IRoleRepository: IRepositoryBase<Role>
{
    Task<Role> GetByKeyAsync(RoleKey roleKey, CancellationToken cancellationToken);
}