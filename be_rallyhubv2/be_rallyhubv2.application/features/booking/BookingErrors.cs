using be_rallyhubv2.application.common;

namespace be_rallyhubv2.application.features.booking;

public static class BookingErrors
{
    public static readonly Error SlotToken = Error.Conflict("Booking.SlotTaken");
    public static readonly Error CampaignCodeAlreadyUsed = Error.Conflict("Booking.CampaignCodeAlreadyUsed");
}