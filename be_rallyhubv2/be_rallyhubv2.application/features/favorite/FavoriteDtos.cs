namespace be_rallyhubv2.application.features.favorite;

public sealed record FavoriteFacilityResponse(Guid FacilityId, string Name, string Address, string? CoverImageUrl, bool IsActive);
