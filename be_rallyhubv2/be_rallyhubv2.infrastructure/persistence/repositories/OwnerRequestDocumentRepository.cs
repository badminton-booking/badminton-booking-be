using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

public sealed class OwnerRequestDocumentRepository(AppDbContext dbContext)
    : RepositoryBase<OwnerRequestDocument>(dbContext), IOwnerRequestDocumentRepository
{
    // TODO(Tâm): TDD-IDENTITY-003 mục 3.4
    public Task<UploadQuota?> GetLatestQuotaAsync(Guid userId, CancellationToken cancellationToken)
        => throw new NotImplementedException();
}
