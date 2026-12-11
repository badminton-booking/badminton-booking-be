namespace be_rallyhubv2.domain;

public static class PlatformConfigRules
{
    public static readonly IReadOnlyDictionary<string, (int Min, int Max)> Ranges =
        new Dictionary<string, (int Min, int Max)>
        {
            ["platform_fee_percent"] = (0, 100),
            ["payment_hold_minutes"] = (1, 60),
            ["settlement_period_days"] = (1, 90),
            ["advance_booking_days"] = (1, 90),
            ["min_booking_minutes"] = (30, 480),
            ["refund_before_hours"] = (0, 168),
        };
}