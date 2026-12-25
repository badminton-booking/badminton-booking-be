using be_rallyhubv2.domain;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.repositories;

//LƯU Ý: BaseEntityConfiguration có sẵn bộ lọc IsDeleted == false cho mọi entity
//=> mọi câu query dưới đây tự bỏ qua lượt thích, cơ sở, ảnh đã xóa nên k cần viết lại điều kiện đó
public sealed class FavoriteFacilityRepository(AppDbContext dbContext) : RepositoryBase<FavoriteFacility>(dbContext), IFavoriteFacilityRepository
{
    public async Task<(IReadOnlyList<FavoriteFacilityItem> Items, int TotalCount)> GetPageAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        //Lớp 1: vẽ ra câu query dùng chung, chưa chạy xuống database
        //join với Facility để lấy tên, địa chỉ và cũng để loại cơ sở đã bị xóa (R9)
        //k lọc Status vì cơ sở tạm ngưng vẫn phải hiện (R8)
        var query = from favorite in Set.AsNoTracking()
                    join facility in DbContext.Set<Facility>() on favorite.FacilityId equals facility.Id
                    where favorite.UserId == userId
                    select new { favorite.CreatedAt, Facility = facility };

        //Lớp 2: đếm tổng, dùng chung query ở trên nên tổng luôn khớp với danh sách
        var totalCount = await query.CountAsync(cancellationToken);

        //Lớp 3: lấy 1 trang, phải OrderBy trước rồi mới Skip/Take thì các trang mới k bị lộn xộn
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Facility.Id) //thích cùng lúc thì xếp theo Id để thứ tự luôn cố định
            .Skip(skip)
            .Take(take)
            .Select(x => new FavoriteFacilityItem(
                x.Facility.Id,
                x.Facility.Name,
                x.Facility.AddressLine + ", " + x.Facility.District + ", " + x.Facility.Province,
                x.Facility.Images.Where(image => image.IsCover).Select(image => image.ImageUrl).FirstOrDefault(), //k có ảnh bìa => null
                x.Facility.Status == FacilityStatus.Active))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<FacilityStatus?> GetFacilityStatusAsync(Guid facilityId, CancellationToken cancellationToken)
        => DbContext.Set<Facility>().AsNoTracking()
            .Where(x => x.Id == facilityId)
            .Select(x => (FacilityStatus?)x.Status) //ép sang nullable, nếu k thì lúc k tìm thấy nó trả ra Draft (giá trị 0) chứ k phải null
            .FirstOrDefaultAsync(cancellationToken);

    //IgnoreQueryFilters = tắt bộ lọc IsDeleted, nếu k thì dòng đã bỏ thích sẽ bị ẩn => handler tưởng chưa có => INSERT trùng
    public Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId, CancellationToken cancellationToken)
        => Set.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId && x.FacilityId == facilityId, cancellationToken);

    //Ngược lại với SoftDeleteAsync: chỉ đụng tới dòng ĐÃ xóa
    public Task<bool> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
        => UpdateOneRowAsync(Set.IgnoreQueryFilters()
            .Where(x => x.UserId == userId && x.FacilityId == facilityId && x.IsDeleted)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.IsDeleted, false)
                .SetProperty(x => x.CreatedAt, now) //danh sách xếp theo CreatedAt nên ghi đè để cơ sở thích lại lên đầu (R10)
                .SetProperty(x => x.UpdatedAt, now), cancellationToken));

    //k cần viết IsDeleted == false vì bộ lọc chung đã lo => bỏ thích lần 2 sẽ k tìm thấy dòng nào
    public Task<bool> SoftDeleteAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
        => UpdateOneRowAsync(Set
            .Where(x => x.UserId == userId
                        && x.FacilityId == facilityId
                        && DbContext.Set<Facility>().Any(facility => facility.Id == x.FacilityId)) //cơ sở phải chưa bị xóa
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.IsDeleted, true)
                .SetProperty(x => x.UpdatedAt, now), cancellationToken));

    //ExecuteUpdateAsync = chạy thẳng 1 câu UPDATE, trả ra số dòng bị ảnh hưởng (giống TryRevokeAsync bên RefreshTokenRepository)
    //nhờ kiểm và ghi nằm trong cùng 1 câu nên bấm 2 lần cùng lúc thì chỉ 1 lần thành công
    //nó k đi qua SaveChanges nên 2 method trên phải tự gán UpdatedAt, và ở đây phải tự dịch lỗi deadlock => 409 thay vì 500 (TDD mục 9)
    private static async Task<bool> UpdateOneRowAsync(Task<int> update)
    {
        try
        {
            return await update == 1;
        }
        catch (Exception exception) when (PostgresErrorTranslator.IsConcurrencyConflict(exception))
        {
            throw new ConcurrencyConflictException(inner: exception);
        }
    }
}
