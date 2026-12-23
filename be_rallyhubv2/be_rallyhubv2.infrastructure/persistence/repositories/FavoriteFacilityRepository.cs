using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.domain.enums;
using MailKit.Search; // FacilityStatus
using Microsoft.EntityFrameworkCore;   // AsNoTracking, CountAsync, ToListAsync...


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
    public async Task<bool> SoftDeleteAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
        //Set đã tự lọc IsDeleted = false (global filter) nên "lượt thích đang hiển thị" khỏi viết lại
        //Any(...) kiểm cơ sở chưa bị xóa: Facility cũng có global filter nên cơ sở đã xóa sẽ không tìm thấy
        //ExecuteUpdateAsync = 1 câu UPDATE chạy thẳng, không tải entity lên, trả về SỐ DÒNG bị ảnh hưởng
        => await Set
            .Where(x => x.UserId == userId
                        && x.FacilityId == facilityId
                        && DbContext.Set<Facility>().Any(f => f.Id == x.FacilityId))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsDeleted, true)
                .SetProperty(x => x.UpdatedAt, now), cancellationToken) == 1;

    // TÂM (List)
    public async Task<(IReadOnlyList<FavoriteFacilityItem> Items, int TotalCount)> GetPageAsync(Guid userId, int skip,
        int take,
        CancellationToken cancellationToken) //nhận vào ID để lấy đúng ID của ng đó và sô trang yêu cầu và số lượng của mỗi trang hiển thị
    {
        //Bước 1-3: nguồn + join + lọc theo user
        // => tạo bộ lọc dùng chung
        var query = from fav in Set.AsNoTracking()
            join facility in DbContext.Set<Facility>()
                on fav.FacilityId equals facility.Id
            where fav.UserId == userId
            select new { fav.CreatedAt, Facility = facility };
        //hiểu ở đây tại sao dùng select new: thì nếu học SQL khi ta join 2 bảng lại ta sẽ được 1 bảng có đầy đủ cột của cả 2 1 dòng sẽ rất là nhiều cột nhma đó là ở khai niệm bảng
        // Còn qua C# ta quy nó về là mỗi dòng là 1 đối tượng, mà ta đang cần 2 dối tượng nên ta sẽ có 1 dòng có 2 đối tượng dduwoj biểu diễn là 
        //{
        //Favorite:{CreateAt}
        //Facility:{ID, name,....}
        //}
        // => LƯU Ý: nãy giờ chưa có chạy query chỉ ra ta đã vẽ ra các bước để query như 1 tấm bản đồ được vẽ lên giấy thôi và tờ giấy đó là query. Nó chỉ  SQL khi gặp CountAsync, ToListAsync
        
        //LƯU Ý cái nữa: ta đã có setup bộ lọc trạng thái IsDeleted ngay ở BaseEntityCf rồi 
        
        //Lớp 2: đếm tổng
        var totalCount = await query.CountAsync(cancellationToken);
        
        //Lớp 3: Lấy một trang
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Facility.Id)//đk th2
            .Skip(skip)
            .Take(take)
            .Select(x => new FavoriteFacilityItem(//với mỗi dòng dựng nó thành kiểu Object đó - chỉ lấy các cột cần hoi
                x.Facility.Id,
                x.Facility.Name,
                x.Facility.AddressLine + ", " + x.Facility.District + ", " + x.Facility.Province,
                DbContext.Set<FacilityImage>()
                    .Where(i => i.FacilityId == x.Facility.Id && i.IsCover)
                    .OrderBy(i => i.DisplayOrder)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(),
                x.Facility.Status == FacilityStatus.Active))//truy vấn con tìm ảnh bìa của mỗi cơ sở, k có thì null
            .ToListAsync(cancellationToken);

            //trả ra cặp giá trị
            return (items, totalCount);

    }
}
