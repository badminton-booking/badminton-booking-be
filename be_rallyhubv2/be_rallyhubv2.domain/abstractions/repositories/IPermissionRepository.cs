namespace be_rallyhubv2.domain.abstractions.repositories;

public interface IPermissionRepository
{
    Task<IReadOnlyList<string>> GetCodeByUserIdAsync(Guid userId, CancellationToken cancellationToken);
}