using be_rallyhubv2.domain.entities;

namespace be_rallyhubv2.domain.repositories;

// Đợt 24 giờ mới nhất của user: bắt đầu lúc nào, đã tải mấy ảnh
public sealed record UploadQuota(DateTimeOffset StartedAt, int Used);

public interface IOwnerRequestDocumentRepository : IRepositoryBase<OwnerRequestDocument>
{
    // null khi user chưa tải ảnh nào. Tính cả ảnh đã xóa mềm (TDD-IDENTITY-003 mục 3.4)
    Task<UploadQuota?> GetLatestQuotaAsync(Guid userId, CancellationToken cancellationToken);
}
