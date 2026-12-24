using be_rallyhubv2.application.common;

namespace be_rallyhubv2.application.features.favorites;

public static class FavoriteErrors
{
    // 422: facilityId là Guid.Empty (POST, DELETE)
    public static readonly Error FacilityIdRequired = Error.Validation("Favorite.FacilityIdRequired");

    // 409, M3: thêm cơ sở đã có trong danh sách (POST)
    public static readonly Error AlreadyExists = Error.Conflict("Favorite.AlreadyExists");

    // 404, M4: bỏ cơ sở không có trong danh sách (DELETE)
    public static readonly Error NotFound = Error.NotFound("Favorite.NotFound");

    // 404, M5: thêm cơ sở không tồn tại hoặc không hoạt động (POST)
    public static readonly Error FacilityUnavailable = Error.NotFound("Favorite.FacilityUnavailable");
}
