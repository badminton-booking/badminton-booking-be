using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.tests.unit.features;

internal sealed class FakeFavoriteFacilityRepository : IFavoriteFacilityRepository
{
    public FacilityStatus? Status { get; set; } = FacilityStatus.Active;
    public FavoriteFacility? Existing { get; set; }
    public int RestoredRows { get; set; }
    public Guid? StatusLookup { get; private set; }
    public (Guid, Guid)? Lookup { get; private set; }
    public (Guid, Guid)? Restore { get; private set; }
    public List<FavoriteFacility> Added { get; } = [];

    public void Add(FavoriteFacility entity) => Added.Add(entity);

    public Task<FacilityStatus?> GetFacilityStatusAsync(Guid facilityId, CancellationToken cancellationToken)
    {
        StatusLookup = facilityId;
        return Task.FromResult(Status);
    }

    public Task<FavoriteFacility?> FindIncludingDeletedAsync(Guid userId, Guid facilityId,
        CancellationToken cancellationToken)
    {
        Lookup = (userId, facilityId);
        return Task.FromResult(Existing);
    }

    public Task<int> RestoreAsync(Guid userId, Guid facilityId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        Restore = (userId, facilityId);
        return Task.FromResult(RestoredRows);
    }
}
