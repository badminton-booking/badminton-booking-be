namespace be_rallyhubv2.domain;

public static class VietnamTime
{
    public static readonly TimeSpan OffSet = TimeSpan.FromHours(7);

    public static DateOnly ToDay(TimeProvider timeProvider)
        => DateOnly.FromDateTime(timeProvider.GetUtcNow().ToOffset(OffSet).DateTime);
    
    public static DateTimeOffset ToUtc(DateOnly date, TimeOnly time)
        => new DateTimeOffset(date.ToDateTime(time), OffSet).ToUniversalTime();
}