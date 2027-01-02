using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

public class UserRepository(AppDbContext dbContext) : RepositoryBase<User>(dbContext), IUserRepository
{

    private IQueryable<User> WithDetails()
        => Set.Include(x => x.Profile)
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.Role);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    => WithDetails().FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

    public Task<User?> GetByExternalLoginAsync(ExternalLoginProvider provider, string subject, CancellationToken cancellationToken)
        => WithDetails().FirstOrDefaultAsync(x => x.ExternalLogins.Any(x => x.Provider == provider && x.ProviderSubject == subject), cancellationToken);

    public Task<User?> GetDetailsAsync(Guid userId, CancellationToken cancellationToken)
        => WithDetails().AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);

    public Task LockAsync(Guid userId, CancellationToken cancellationToken)
        => DbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM users WHERE id = {userId} FOR NO KEY UPDATE", cancellationToken);

    public async Task LockAndReloadAsync(User user, CancellationToken cancellationToken)
    {
        await LockAsync(user.Id, cancellationToken);
        // EF trả lại object đang track với giá trị cũ, nên phải tải lại
        await DbContext.Entry(user).ReloadAsync(cancellationToken);
    }
}