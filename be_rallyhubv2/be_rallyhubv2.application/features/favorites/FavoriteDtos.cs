namespace be_rallyhubv2.application.features.favorites;

//Tại sao lại k trả ra Entity => Vì nếu chỉ trả Entity thì ta lại thiếu field để hiển thị trả ra mà lại còn lộ các field k cần thiết
public sealed record FavoriteFacilityResponse(
    Guid FacilityId,
    string Name,
    string Address,         //ghép từ số nhà, quận, tỉnh
    string? CoverImageUrl,  //cơ sở có thể chưa có ảnh bìa => được phép null
    bool IsActive);         //false = cơ sở đang tạm ngưng (R8)
