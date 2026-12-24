using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.seeding;

public sealed class ReferenceDataSeeder(AppDbContext db)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var roles = await db.Set<Role>().ToDictionaryAsync(role => role.RoleKey, cancellationToken);
        foreach (var (key, name) in ReferenceData.Roles)
        {
            if (roles.ContainsKey(key)) continue;

            var role = new Role
            {
                RoleKey = key,
                Name = name
            };

            db.Add(role);
            roles[key] = role;
        }

        var permissions = await db.Set<Permission>().ToDictionaryAsync(permission => permission.Code, cancellationToken);
        foreach (var (code, description) in ReferenceData.Permissions)
        {
            if (permissions.ContainsKey(code)) continue;

            var permission = new Permission
            {
                Code = code,
                Description = description
            };
            db.Add(permission);
            permissions[code] = permission;
        }

        var existingLinks = (await db.Set<RolePermission>()
                .Select(link => new { link.RoleId, link.PermissionId })
                .ToListAsync(cancellationToken))
            .Select(link => (link.RoleId, link.PermissionId))//đổi object thành tuple
            .ToHashSet();

        foreach (var (roleKey, codes) in ReferenceData.RolePermissions)
        {
            foreach (var code in codes)
            {
                var link = (RoleId: roles[roleKey].Id, PermissionId: permissions[code].Id);
                if (!existingLinks.Add(link)) continue;

                db.Add(new RolePermission { RoleId = link.RoleId, PermissionId = link.PermissionId });
            }
        }

        var existingKeys = await db.Set<Config>()
            .Where(x => x.Scope == ConfigScope.Platform)
            .Select(x => x.Key)
            .ToListAsync(cancellationToken);

        foreach (var (key, value) in ReferenceData.PlatformConfigs)
        {
            if (existingKeys.Contains(key)) continue;

            db.Add(new Config { Scope = ConfigScope.Platform, Key = key, Value = value });
        }

        await db.SaveChangesAsync(cancellationToken);

    }


}

public static class ReferenceData
{
    public static readonly IReadOnlyList<(RoleKey Key, string Name)> Roles = new[]
    {
        (RoleKey.Customer, "Khách hàng"),
        (RoleKey.Owner, "Chủ sân"),
        (RoleKey.Staff, "Nhân viên sân"),
        (RoleKey.Admin, "Quản trị viên"),
    };

    public static readonly IReadOnlyList<(string Code, string Description)> Permissions = new[]
    {
        (PermissionCodes.BookingCreate, "Đặt sân"),
        (PermissionCodes.FeedbackCreate, "Đánh giá sân đã chơi"),
        (PermissionCodes.OwnerRequestCreate, "Gửi đơn đăng ký làm chủ sân"),
        (PermissionCodes.FacilityManage, "Tạo/sửa/xóa cơ sở, sân, bộ lịch, giá"),
        (PermissionCodes.FacilityStaffManage, "Thêm/gỡ nhân viên cho cơ sở"),
        (PermissionCodes.FacilityBookingView, "Xem booking và thông tin khách của cơ sở"),
        (PermissionCodes.FacilitySlotManage, "Vận hành slot: block/mở block, gộp/tách, chỉnh slot thường"),
        (PermissionCodes.FacilityCourtStatus, "Đổi trạng thái sân con: đóng/mở tạm (bảo trì, hỏng sân)"),
        (PermissionCodes.FacilityRevenueView, "Xem doanh thu cơ sở"),
        (PermissionCodes.CampaignManage, "Tạo/sửa chương trình giảm giá"),
        (PermissionCodes.OwnerRequestReview, "Duyệt/từ chối đơn đăng ký chủ sân"),
        (PermissionCodes.FacilityReview, "Duyệt/từ chối/đình chỉ cơ sở"),
        (PermissionCodes.UserManage, "Xem, khóa, mở khóa tài khoản"),
        (PermissionCodes.ReportHandle, "Tiếp nhận và trả lời report"),
        (PermissionCodes.FinanceManage, "Hoàn tiền, payout, xem giao dịch toàn hệ thống"),
        (PermissionCodes.SystemConfigManage, "Sửa cấu hình hệ thống"),
        (PermissionCodes.FavoriteFacilityManage, "Thêm, xóa và lấy danh sách ưu thích"),    //bổ sung quyền mới vào
    };

    public static readonly IReadOnlyDictionary<RoleKey, string[]> RolePermissions =
        new Dictionary<RoleKey, string[]>
        {
            [RoleKey.Customer] =
            [
                PermissionCodes.BookingCreate,
                PermissionCodes.FeedbackCreate,
                PermissionCodes.OwnerRequestCreate,
                //cập nhật thêm quyền mới cho customer
                PermissionCodes.FavoriteFacilityManage,
            ],
            [RoleKey.Owner] =
            [
                PermissionCodes.FacilityManage,
                PermissionCodes.FacilityStaffManage,
                PermissionCodes.FacilityBookingView,
                PermissionCodes.FacilitySlotManage,
                PermissionCodes.FacilityCourtStatus,
                PermissionCodes.FacilityRevenueView,
                PermissionCodes.CampaignManage,
            ],
            [RoleKey.Staff] =
            [
                PermissionCodes.FacilityBookingView,
                PermissionCodes.FacilitySlotManage,
                PermissionCodes.FacilityCourtStatus,
            ],
            [RoleKey.Admin] =
            [
                PermissionCodes.OwnerRequestReview,
                PermissionCodes.FacilityReview,
                PermissionCodes.UserManage,
                PermissionCodes.ReportHandle,
                PermissionCodes.FinanceManage,
                PermissionCodes.CampaignManage,
                PermissionCodes.SystemConfigManage,
            ],
        };

    public static readonly IReadOnlyList<(string Key, string Value)> PlatformConfigs = new[]
    {
        ("platform_fee_percent", "10"),
        ("payment_hold_minutes", "10"),
        ("settlement_period_days", "7"),
        ("advance_booking_days", "3"),
        ("min_booking_minutes", "60"),
        ("refund_before_hours", "24"),
    };
}
