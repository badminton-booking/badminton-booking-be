using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

//===== PHÂN CÔNG (TDD-FAVORITE-001) =====
//Mỗi method đang là khung "throw new NotImplementedException()". Ai được giao method nào thì CHỈ thay thân method đó
//Không đổi chữ ký, không sửa method của người kia, không xóa dòng trống giữa các method => git ghép được 2 bên mà không xung đột
//Nếu cần thêm using: thêm ở đầu file (2 người cùng thêm thì có thể xung đột 1-2 dòng, giải quyết bằng cách giữ cả hai)
public sealed class FavoriteFacilityRepository(AppDbContext dbContext) : RepositoryBase<FavoriteFacility>(dbContext), IFavoriteFacilityRepository
{
    // HUY (Add)
    public Task<Facility?> GetFacilityAsync(Guid facilityId, CancellationToken cancellationToken)
        => throw new NotImplementedException();

    // HUY (Add)
    public Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId, CancellationToken cancellationToken)
        => throw new NotImplementedException();

    // HUY (Add)
    public Task<bool> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
        => throw new NotImplementedException();

    // TÂM (Remove)
    public Task<bool> SoftDeleteAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
        => throw new NotImplementedException();

    // TÂM (List)
    public Task<(IReadOnlyList<FavoriteFacilityItem> Items, int TotalCount)> GetPageAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
        => throw new NotImplementedException();
}
