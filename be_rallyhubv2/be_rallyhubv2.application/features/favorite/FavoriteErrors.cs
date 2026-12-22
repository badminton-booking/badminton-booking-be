using be_rallyhubv2.application.common;

namespace be_rallyhubv2.application.features.favorite;

public static class FavoriteErrors
{
    public static readonly Error FacilityIdRequired = Error.Validation("Favorite.FacilityIdRequired");

    public static readonly Error AlreadyExists = Error.Conflict("Favorite.AlreadyExists");
    public static readonly Error NotFound = Error.NotFound("Favorite.NotFound");
    public static readonly Error FacilityUnavailable = Error.NotFound("Favorite.FacilityUnavailable");
}
