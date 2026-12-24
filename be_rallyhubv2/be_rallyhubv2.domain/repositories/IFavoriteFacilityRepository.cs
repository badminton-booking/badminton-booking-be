using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.domain.repositories;

//1 dòng trong danh sách yêu thích
//Tại sao k dùng luôn FavoriteFacilityResponse => vì nó nằm ở application, mà domain k được phép biết tới application
public sealed record FavoriteFacilityItem(Guid FacilityId, string Name, string Address, string? CoverImageUrl, bool IsActive);

//Interface chỉ nói "làm được gì", còn làm như thế nào thì FavoriteFacilityRepository ở infrastructure lo
public interface IFavoriteFacilityRepository : IRepositoryBase<FavoriteFacility>
{
    //List: 1 trang các cơ sở đang thích của user, lần thích gần nhất đứng đầu
    Task<(IReadOnlyList<FavoriteFacilityItem> Items, int TotalCount)> GetPageAsync(Guid userId, int skip, int take, CancellationToken cancellationToken);

    //Add: trạng thái của cơ sở, null khi cơ sở k tồn tại hoặc đã bị xóa
    Task<FacilityStatus?> GetFacilityStatusAsync(Guid facilityId, CancellationToken cancellationToken);

    //Add: lượt thích của user với cơ sở này, tính cả dòng đã xóa mềm
    Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId, CancellationToken cancellationToken);

    //Add: true khi khôi phục được đúng 1 dòng đã bỏ thích
    Task<bool> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken);

    //Remove: true khi bỏ thích được đúng 1 dòng
    Task<bool> SoftDeleteAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken);
}
