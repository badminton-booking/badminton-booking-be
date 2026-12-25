using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.domain.repositories;

public interface IUserRepository : IRepositoryBase<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    Task<User?> GetByExternalLoginAsync(ExternalLoginProvider provider, string subject, CancellationToken cancellationToken);

    Task<User?> GetDetailsAsync(Guid userId, CancellationToken cancellationToken);

    // Khóa dòng user tới hết transaction. Gọi TRƯỚC khi đọc user
    Task LockAsync(Guid userId, CancellationToken cancellationToken);

    // Dùng khi đã đọc user trước khi khóa: khóa rồi tải lại giá trị mới nhất
    Task LockAndReloadAsync(User user, CancellationToken cancellationToken);
}