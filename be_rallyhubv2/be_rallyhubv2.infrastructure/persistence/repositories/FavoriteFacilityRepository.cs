using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

public sealed class FavoriteFacilityRepository(AppDbContext dbContext)
    : RepositoryBase<FavoriteFacility>(dbContext), IFavoriteFacilityRepository
{
    public Task<FacilityStatus?> GetFacilityStatusAsync(Guid facilityId, CancellationToken cancellationToken)
        => DbContext.Facilities.AsNoTracking()
            .Where(facility => facility.Id == facilityId)
            // Ép sang enum nullable để khi không tìm thấy cơ sở, kết quả là null thay vì Draft (0).
            .Select(facility => (FacilityStatus?)facility.Status)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId, CancellationToken cancellationToken)
        => ByUserAndFacility(userId, facilityId).AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    public Task<int> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
        => ByUserAndFacility(userId, facilityId)
            // Kiểm tra lại ngay khi ghi để hai request đồng thời không cùng khôi phục một lượt thích.
            .Where(favorite => favorite.IsDeleted)
            .ExecuteUpdateAsync(update => update
                .SetProperty(favorite => favorite.IsDeleted, false)
                // Danh sách sắp theo CreatedAt nên cơ sở vừa thích lại sẽ lên đầu.
                .SetProperty(favorite => favorite.CreatedAt, now)
                .SetProperty(favorite => favorite.UpdatedAt, now), cancellationToken);

    // IQueryable chỉ xây dựng truy vấn. BaseEntityConfiguration dùng HasQueryFilter
    // để EF Core tự thêm điều kiện IsDeleted == false khi truy vấn FavoriteFacility.
    // IgnoreQueryFilters bỏ qua bộ lọc đó để tìm và khôi phục lượt thích đã xóa mềm.
    // Điều kiện Where bên dưới vẫn giới hạn đúng người dùng và cơ sở.
    // Ví dụ Huy bỏ thích sân A. Dòng cũ vẫn còn trong database với IsDeleted = true.
    // Nếu bỏ IgnoreQueryFilters(), EF Core thêm điều kiện IsDeleted = false nên loại dòng đó.
    // Khi không còn dòng nào khớp, SingleOrDefaultAsync() trong FindIncludingDeletedAsync trả về null.
    // Có IgnoreQueryFilters(), handler tìm thấy dòng cũ v.
    private IQueryable<FavoriteFacility> ByUserAndFacility(Guid userId, Guid facilityId)
        => Set.IgnoreQueryFilters()
            .Where(favorite => favorite.UserId == userId && favorite.FacilityId == facilityId);
}
