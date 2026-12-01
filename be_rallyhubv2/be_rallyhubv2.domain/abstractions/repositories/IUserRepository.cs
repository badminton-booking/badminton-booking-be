using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.domain.abstractions.repositories;

public interface IUserRepository: IRepositoryBase<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);
    
    Task<User?> GetByExternalLoginAsync(ExternalLoginProvider  provider, string subject, CancellationToken cancellationToken);
    
    Task<User?> GetDetailsAsync(Guid userId, CancellationToken cancellationToken);
}