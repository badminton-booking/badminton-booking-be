using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.persistence;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.support;

// Dựng dữ liệu tối thiểu để đặt sân được: chủ sân -> cơ sở -> 2 sân, 2 khách, 1 mã giảm giá.
// Mỗi lần gọi tạo bộ mới nên các test dùng chung database không đụng nhau.
public sealed record BookingScenario(
    Guid CustomerId,
    Guid OtherCustomerId,
    Guid FacilityId,
    Guid CourtId,
    Guid OtherCourtId,
    Guid CampaignCodeId)
{
    public static readonly DateTimeOffset SevenPm = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public static async Task<BookingScenario> CreateAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var owner = NewUser();
        var customer = NewUser();
        var otherCustomer = NewUser();

        var ownerRequest = new OwnerRequest
        {
            User = owner,
            Status = OwnerRequestStatus.Approved,
            BusinessName = "Test",
            LegalRepresentativeName = "Test",
            IdentityFrontImageUrl = "front",
            IdentityBackImageUrl = "back"
        };
        var ownerProfile = new OwnerProfile
        {
            User = owner,
            ApprovedOwnerRequest = ownerRequest,
            BusinessName = "Test"
        };
        var facility = new Facility
        {
            OwnerProfile = ownerProfile,
            Name = "Facility",
            AddressLine = "1 Test",
            Province = "HCM",
            District = "1"
        };
        var court = new Court { Facility = facility, Name = "Court 1" };
        var otherCourt = new Court { Facility = facility, Name = "Court 2" };
        var campaignCode = new CampaignCode
        {
            Code = "T" + Guid.NewGuid().ToString("N")[..20].ToUpperInvariant(),
            Visibility = CampaignCodeVisibility.Public,
            Campaign = new Campaign
            {
                CreatedByUser = owner,
                Name = "Campaign",
                DiscountType = CampaignDiscountType.FixedAmount,
                DiscountAmount = 10_000,
                StartsAt = SevenPm.AddYears(-1),
                EndsAt = SevenPm.AddYears(1)
            }
        };

        db.AddRange(customer, otherCustomer, court, otherCourt, campaignCode);
        await db.SaveChangesAsync();

        return new BookingScenario(
            customer.Id, otherCustomer.Id, facility.Id, court.Id, otherCourt.Id, campaignCode.Id);
    }

    // Một booking có đúng 1 lượt đặt dài 1 giờ.
    public BookingDetail NewDetail(
        Guid courtId,
        DateTimeOffset startAt,
        Guid? customerId = null,
        bool useCampaignCode = false,
        BookingStatus status = BookingStatus.PendingPayment)
    {
        var discount = useCampaignCode ? 10_000 : 0;

        return new BookingDetail
        {
            CourtId = courtId,
            Status = Enum.Parse<BookingDetailStatus>(status.ToString()),
            StartAt = startAt,
            EndAt = startAt.AddHours(1),
            OriginalAmount = 100_000,
            DiscountAmount = discount,
            FinalAmount = 100_000 - discount,
            Booking = new Booking
            {
                UserId = customerId ?? CustomerId,
                FacilityId = FacilityId,
                BookingCode = Guid.NewGuid().ToString("N")[..20].ToUpperInvariant(),
                Status = status,
                SubtotalAmount = 100_000,
                DiscountAmount = discount,
                TotalAmount = 100_000 - discount,
                CampaignCodeId = useCampaignCode ? CampaignCodeId : null,
                CampaignSnapshot = useCampaignCode ? """{"funded_by":"OWNER"}""" : null,
                ContactName = "Test",
                ContactPhone = "0900000000"
            }
        };
    }

    private static User NewUser() => new() { Email = $"{Guid.NewGuid():N}@example.com" };
}