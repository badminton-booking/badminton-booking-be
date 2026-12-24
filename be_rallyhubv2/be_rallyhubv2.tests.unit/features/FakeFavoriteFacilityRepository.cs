using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.tests.unit.features;

//null = chưa đăng nhập
internal sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
{
    public bool IsAuthenticated => userId is not null;
    public Guid? UserId => userId;
}

//Repository giả, đi theo FakeConfigRepository: test dặn trước kết quả trả ra, rồi xem lại handler đã truyền gì vào
internal sealed class FakeFavoriteFacilityRepository : IFavoriteFacilityRepository
{
    //List
    public IReadOnlyList<FavoriteFacilityItem> PageItems { get; set; } = [];
    public int PageTotal { get; set; }
    public (Guid UserId, int Skip, int Take)? PageCall { get; private set; } //null = handler chưa gọi tới

    //Add
    public FacilityStatus? Status { get; set; } //null = k có cơ sở
    public FavoriteFacility? Existing { get; set; }
    public bool RestoreResult { get; set; }
    public (Guid UserId, Guid FacilityId)? FindCall { get; private set; }
    public (Guid UserId, Guid FacilityId, DateTimeOffset Now)? RestoreCall { get; private set; }
    public List<FavoriteFacility> Added { get; } = [];

    //Remove
    public bool SoftDeleteResult { get; set; }
    public (Guid UserId, Guid FacilityId, DateTimeOffset Now)? SoftDeleteCall { get; private set; }

    public Task<(IReadOnlyList<FavoriteFacilityItem> Items, int TotalCount)> GetPageAsync(
        Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        PageCall = (userId, skip, take);
        return Task.FromResult((PageItems, PageTotal));
    }

    public Task<FacilityStatus?> GetFacilityStatusAsync(Guid facilityId, CancellationToken cancellationToken)
        => Task.FromResult(Status);

    public Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId, CancellationToken cancellationToken)
    {
        FindCall = (userId, facilityId);
        return Task.FromResult(Existing);
    }

    public Task<bool> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        RestoreCall = (userId, facilityId, now);
        return Task.FromResult(RestoreResult);
    }

    public void Add(FavoriteFacility entity) => Added.Add(entity);

    public Task<bool> SoftDeleteAsync(Guid userId, Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        SoftDeleteCall = (userId, facilityId, now);
        return Task.FromResult(SoftDeleteResult);
    }

    public Task<FavoriteFacility?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => throw new NotSupportedException();

    public void Remove(FavoriteFacility entity) => throw new NotSupportedException();
}
