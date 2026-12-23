using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.tests.unit.features;


public sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
{
    public bool IsAuthenticated => userId is not null;
    public Guid? UserId => userId;
}

public class FakeFavoriteFacilityRepository : IFavoriteFacilityRepository
{
    public Task<FavoriteFacility?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public void Add(FavoriteFacility entity)
    {
        throw new NotImplementedException();
    }

    public void Remove(FavoriteFacility entity)
    {
        throw new NotImplementedException();
    }

    public Task<Facility?> GetFacilityAsync(Guid facilityId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<bool> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    //Remove: kết quả test dặn repository trả + lời gọi handler đã truyền vào
    public bool SoftDeleteResult { get; set; }
    public (Guid UserId, Guid FacilityId, DateTimeOffset Now)? SoftDeleteCall { get; private set; }

    public Task<bool> SoftDeleteAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        SoftDeleteCall = (userId, facilityId, now);
        return Task.FromResult(SoftDeleteResult);
    }

    //List: kết quả test dặn repository trả + lời gọi handler đã truyền vào (null = chưa ai gọi)
    public IReadOnlyList<FavoriteFacilityItem> PageItems { get; set; } = [];
    public int PageTotal { get; set; }
    public (Guid UserId, int Skip, int Take)? PageCall { get; private set; }

    public Task<(IReadOnlyList<FavoriteFacilityItem> Items, int TotalCount)> GetPageAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        PageCall = (userId, skip, take);
        return Task.FromResult((PageItems, PageTotal));
    }
}

//đồng hồ giả luôn trả đúng 1 thời điểm để test kiểm được UpdatedAt chính xác
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
