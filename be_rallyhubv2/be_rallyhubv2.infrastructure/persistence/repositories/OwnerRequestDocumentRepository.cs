using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.repositories;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

public sealed class OwnerRequestDocumentRepository(AppDbContext dbContext)
    : RepositoryBase<OwnerRequestDocument>(dbContext), IOwnerRequestDocumentRepository
{
    // Gom ảnh của user theo đợt, lấy đợt mới nhất kèm số ảnh trong đợt đó
    public Task<UploadQuota?> GetLatestQuotaAsync(Guid userId, CancellationToken cancellationToken)
        => Set.IgnoreQueryFilters().AsNoTracking() //tắt bộ lọc IsDeleted: ảnh đã xóa vẫn tính lượt
            .Where(x => x.UserId == userId)
            .GroupBy(x => x.QuotaStartedAt)
            .OrderByDescending(batch => batch.Key)
            .Select(batch => new UploadQuota(batch.Key, batch.Count()))
            .FirstOrDefaultAsync(cancellationToken);
}
