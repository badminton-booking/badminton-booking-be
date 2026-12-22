namespace be_rallyhubv2.domain;

public static class PermissionCodes
{
    //danh sách định danh các quyền mà hệ thống sử dụng
    public const string BookingCreate = "booking.create";
    //chỉ định nghĩa tên của một quyền
    //Chứ chưa gán quyền, chưa thêm permission vào database
    //gán permission cho customer
    //ktra ng dùng có permission
    // => những công việc đó sẽ thuộc 1 thành phần khác triển khai
    public const string FeedbackCreate = "feedback.create";
    public const string OwnerRequestCreate = "owner_request.create";

    public const string FacilityManage = "facility.manage";
    public const string FacilityStaffManage = "facility_staff.manage";
    public const string FacilityBookingView = "facility_booking.view";
    public const string FacilitySlotManage = "facility_slot.manage";
    public const string FacilityCourtStatus = "facility_court.status";
    public const string FacilityRevenueView = "facility_revenue.view";
    public const string CampaignManage = "campaign.manage";

    public const string OwnerRequestReview = "owner_request.review";
    public const string FacilityReview = "facility.review";
    public const string UserManage = "user.manage";
    public const string ReportHandle = "report.handle";
    public const string FinanceManage = "finance.manage";
    public const string SystemConfigManage = "system_config.manage";
    
    //favorite-facility
    public const string FavoriteFacilityManage = "favorite_facility.manage";
    
}