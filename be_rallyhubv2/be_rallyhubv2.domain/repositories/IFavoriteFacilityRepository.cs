using be_rallyhubv2.domain.entities;

namespace be_rallyhubv2.domain.repositories;

// Một dòng trong danh sách yêu thích. Đặt ở domain vì domain không được tham chiếu application.
public sealed record FavoriteFacilityItem(Guid FacilityId, string Name, string Address, string? CoverImageUrl, bool IsActive);

//===== PHÂN CÔNG (TDD-FAVORITE-001) =====
//Đây là "hợp đồng" chung của 2 người. Chữ ký 5 method dưới đây ĐÃ CHỐT, ai muốn đổi thì báo người kia trước
//Huy (Add):                 GetFacilityAsync, FindIncludingDeletedAsync, RestoreAsync (+ Add có sẵn từ IRepositoryBase)
//Tâm (Remove + List):       SoftDeleteAsync, GetPageAsync
public interface IFavoriteFacilityRepository : IRepositoryBase<FavoriteFacility>
{
    // HUY (Add): Facility chưa xóa (global filter), null nếu không có.
    Task<Facility?> GetFacilityAsync(Guid facilityId, CancellationToken cancellationToken);

    // HUY (Add): tìm cả dòng đã xóa (IgnoreQueryFilters).
    Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId, CancellationToken cancellationToken);

    // HUY (Add): UPDATE có điều kiện IsDeleted = true. true khi đúng 1 dòng bị ảnh hưởng.
    Task<bool> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken);

    // TÂM (Remove): UPDATE có điều kiện IsDeleted = false và Facility chưa xóa. true khi đúng 1 dòng bị ảnh hưởng.
    Task<bool> SoftDeleteAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken);

    // TÂM (List): dòng chính chủ chưa xóa, join Facility chưa xóa, OrderBy CreatedAt DESC, FacilityId ASC.
    Task<(IReadOnlyList<FavoriteFacilityItem> Items, int TotalCount)> GetPageAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);
}
